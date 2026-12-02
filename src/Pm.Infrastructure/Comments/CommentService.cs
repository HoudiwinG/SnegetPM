using Microsoft.EntityFrameworkCore;
using Pm.Application.Comments;
using Pm.Application.Common;
using Pm.Application.Notifications;
using Pm.Application.Visibility;
using Pm.Application.Auth;
using Pm.Domain.Auth;
using Pm.Domain.Entities;
using Pm.Domain.Enums;
using Pm.Infrastructure.Auth;
using Pm.Infrastructure.Persistence;

namespace Pm.Infrastructure.Comments;

public sealed class CommentService(AppDbContext db, IAuthService auth, IVisibilityPolicy visibility, IUserNotifier notifier) : ICommentService
{
    public async Task<CommentDto> AddAsync(Guid taskId, CreateCommentRequest request, Guid actorUserId, CancellationToken ct = default)
    {
        if (string.IsNullOrWhiteSpace(request.Body))
            throw new AppException("Комментарий пуст.");

        var actor = await auth.GetActorAsync(actorUserId, ct)
                    ?? throw new AppException("Пользователь не найден.", 401);

        var task = await db.Tasks.Include(t => t.Assignee).FirstOrDefaultAsync(t => t.Id == taskId, ct)
                   ?? throw new AppException("Задача не найдена.", 404);

        EnsureCanView(task, actor);

        var comment = new TaskComment
        {
            TaskId = taskId,
            AuthorUserId = actorUserId,
            Body = request.Body.Trim(),
            CreatedAt = DateTime.UtcNow
        };
        db.TaskComments.Add(comment);
        db.WorkEvents.Add(new WorkEvent
        {
            TaskId = taskId,
            ActorUserId = actorUserId,
            EventType = "Comment",
            Summary = "Добавлен комментарий",
            OccurredAt = DateTime.UtcNow
        });

        if (task.AssigneeId is Guid aid && aid != actorUserId)
            await notifier.NotifyAsync(aid, "Новый комментарий", request.Body.Trim(), taskId, actorUserId, "Comment", ct);

        await db.SaveChangesAsync(ct);

        var author = await db.Users.AsNoTracking().FirstAsync(u => u.Id == actorUserId, ct);
        return new CommentDto(comment.Id, taskId, actorUserId, author.Login, comment.Body, comment.CreatedAt);
    }

    public async Task<IReadOnlyList<CommentDto>> ListAsync(Guid taskId, Guid actorUserId, CancellationToken ct = default)
    {
        var actor = await auth.GetActorAsync(actorUserId, ct)
                    ?? throw new AppException("Пользователь не найден.", 401);
        var task = await db.Tasks.AsNoTracking().FirstOrDefaultAsync(t => t.Id == taskId, ct)
                   ?? throw new AppException("Задача не найдена.", 404);
        EnsureCanView(task, actor);

        return await db.TaskComments.AsNoTracking()
            .Include(c => c.Author)
            .Where(c => c.TaskId == taskId)
            .OrderBy(c => c.CreatedAt)
            .Select(c => new CommentDto(c.Id, c.TaskId, c.AuthorUserId, c.Author.Login, c.Body, c.CreatedAt))
            .ToListAsync(ct);
    }

    private void EnsureCanView(WorkTask task, VisibilityActor actor)
    {
        if (!(visibility.CanViewTask(task, actor)
              || visibility.CanViewTask(task, actor, VisibilityContext.MyDay)
              || visibility.CanViewTask(task, actor, VisibilityContext.MyRequests)
              || actor.IsHeadOf(task.DepartmentId)
              || actor.IsAdmin
              || (AuthorizationGuard.Allows(actor, PermissionKeys.ManageProjects) && task.ProjectId is not null)))
            throw new AppException("Нет доступа к задаче.", 403);
    }
}

public sealed class NotificationService(AppDbContext db) : INotificationService
{
    public async Task<IReadOnlyList<NotificationDto>> ListMineAsync(Guid actorUserId, bool unreadOnly = false, CancellationToken ct = default)
    {
        var q = db.Notifications.AsNoTracking().Where(n => n.UserId == actorUserId);
        if (unreadOnly) q = q.Where(n => !n.IsRead);
        return await q.OrderByDescending(n => n.CreatedAt)
            .Select(n => new NotificationDto(
                n.Id,
                n.Title,
                n.Body,
                n.Link,
                n.IsRead,
                n.CreatedAt,
                n.RelatedTaskId,
                n.ActorUserId,
                n.ActorDisplayName,
                n.Actor != null ? n.Actor.Login : null,
                n.SourceKind))
            .ToListAsync(ct);
    }

    public async Task MarkReadAsync(Guid notificationId, Guid actorUserId, CancellationToken ct = default)
    {
        var n = await db.Notifications.FirstOrDefaultAsync(x => x.Id == notificationId && x.UserId == actorUserId, ct)
                ?? throw new AppException("Уведомление не найдено.", 404);
        n.IsRead = true;
        await db.SaveChangesAsync(ct);
    }
}
