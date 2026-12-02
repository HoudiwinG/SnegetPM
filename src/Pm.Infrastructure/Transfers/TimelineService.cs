using Microsoft.EntityFrameworkCore;
using Pm.Application.Auth;
using Pm.Application.Common;
using Pm.Application.Transfers;
using Pm.Application.Visibility;
using Pm.Domain.Auth;
using Pm.Domain.Enums;
using Pm.Infrastructure.Auth;
using Pm.Infrastructure.Persistence;

namespace Pm.Infrastructure.Transfers;

public sealed class TimelineService(AppDbContext db, IAuthService auth, IVisibilityPolicy visibility) : ITimelineService
{
    public async Task<IReadOnlyList<TimelineItemDto>> GetTimelineAsync(Guid taskId, Guid actorUserId, CancellationToken ct = default)
    {
        var actor = await auth.GetActorAsync(actorUserId, ct)
                    ?? throw new AppException("Пользователь не найден.", 401);

        var task = await db.Tasks.AsNoTracking().FirstOrDefaultAsync(t => t.Id == taskId, ct)
                   ?? throw new AppException("Задача не найдена.", 404);

        var canView = visibility.CanViewTask(task, actor)
                      || visibility.CanViewTask(task, actor, VisibilityContext.MyDay)
                      || visibility.CanViewTask(task, actor, VisibilityContext.MyRequests)
                      || actor.IsHeadOf(task.DepartmentId)
                      || actor.IsAdmin
                      || (AuthorizationGuard.Allows(actor, PermissionKeys.ManageProjects) && task.ProjectId is not null);

        if (!canView)
            throw new AppException("Нет доступа к истории задачи.", 403);

        var events = await db.WorkEvents.AsNoTracking()
            .Include(e => e.Actor)
            .Where(e => e.TaskId == taskId)
            .OrderBy(e => e.OccurredAt)
            .ToListAsync(ct);

        var transfers = await db.TaskTransferRequests.AsNoTracking()
            .Include(t => t.FromDepartment)
            .Include(t => t.ToDepartment)
            .Include(t => t.Initiator)
            .Where(t => t.TaskId == taskId)
            .OrderBy(t => t.CreatedAt)
            .ToListAsync(ct);

        var comments = await db.TaskComments.AsNoTracking()
            .Include(c => c.Author)
            .Where(c => c.TaskId == taskId)
            .OrderBy(c => c.CreatedAt)
            .ToListAsync(ct);

        var items = new List<TimelineItemDto>();

        foreach (var e in events)
        {
            items.Add(new TimelineItemDto(
                e.OccurredAt,
                e.EventType,
                e.Summary,
                e.Actor?.Login,
                string.IsNullOrWhiteSpace(e.PayloadJson) ? null : e.PayloadJson));
        }

        foreach (var t in transfers)
        {
            items.Add(new TimelineItemDto(
                t.CreatedAt,
                "TransferSegment",
                $"Перевод {t.FromDepartment.Code} → {t.ToDepartment.Code}: {TransferStatusRu(t.Status)}",
                t.Initiator.Login,
                new
                {
                    t.Id,
                    status = t.Status.ToString(),
                    from = t.FromDepartment.Code,
                    to = t.ToDepartment.Code,
                    t.Reason,
                    t.SourceReviewComment,
                    t.TargetReviewComment,
                    t.SourceReviewedAt,
                    t.TargetReviewedAt,
                    t.CompletedAt
                }));
        }

        foreach (var c in comments)
        {
            items.Add(new TimelineItemDto(
                c.CreatedAt,
                "Comment",
                c.Body,
                c.Author.Login,
                null));
        }

        return items.OrderBy(i => i.OccurredAt).ToList();
    }

    private static string TransferStatusRu(TransferRequestStatus status) => status switch
    {
        TransferRequestStatus.PendingSource => "ожидает источника",
        TransferRequestStatus.PendingTarget => "ожидает принимающего",
        TransferRequestStatus.Approved => "одобрено",
        TransferRequestStatus.Rejected => "отклонено",
        _ => status.ToString()
    };
}
