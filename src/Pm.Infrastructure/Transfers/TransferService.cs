using Microsoft.EntityFrameworkCore;
using Pm.Application.Auth;
using Pm.Application.Common;
using Pm.Application.Notifications;
using Pm.Application.Transfers;
using Pm.Application.Visibility;
using Pm.Domain.Auth;
using Pm.Domain.Entities;
using Pm.Domain.Enums;
using Pm.Infrastructure.Auth;
using Pm.Infrastructure.Persistence;

namespace Pm.Infrastructure.Transfers;

public sealed class TransferService(AppDbContext db, IAuthService auth, IVisibilityPolicy visibility, IUserNotifier notifier) : ITransferService
{
    public async Task<TransferDto> RequestAsync(Guid taskId, CreateTransferRequest request, Guid actorUserId, CancellationToken ct = default)
    {
        if (string.IsNullOrWhiteSpace(request.Reason))
            throw new AppException("Причина перенаправления обязательна.");

        var actor = await RequireActor(actorUserId, ct);
        var task = await db.Tasks.Include(t => t.Department).FirstOrDefaultAsync(t => t.Id == taskId, ct)
                   ?? throw new AppException("Задача не найдена.", 404);

        EnsureCanView(task, actor);

        var canRequest =
            actor.IsAdmin
            || task.AssigneeId == actorUserId
            || actor.IsHeadOf(task.DepartmentId)
            || AuthorizationGuard.Allows(actor, PermissionKeys.ApproveTransfers, task.DepartmentId);

        if (!canRequest)
            throw new AppException("Перенаправление инициирует исполнитель или Head.", 403);

        if (task.Status is WorkTaskStatus.Done or WorkTaskStatus.Rejected)
            throw new AppException("Нельзя перенаправить закрытую/отклонённую задачу.");

        if (await db.TaskTransferRequests.AnyAsync(
                t => t.TaskId == taskId && (t.Status == TransferRequestStatus.PendingSource || t.Status == TransferRequestStatus.PendingTarget), ct))
            throw new AppException("У задачи уже есть активное перенаправление.");

        if (!await db.Departments.AnyAsync(d => d.Id == request.ToDepartmentId && d.IsActive, ct))
            throw new AppException("Целевой отдел не найден.", 404);

        if (task.ProjectId is Guid projectId)
        {
            var active = await db.ProjectDepartments.AnyAsync(
                pd => pd.ProjectId == projectId
                      && pd.DepartmentId == request.ToDepartmentId
                      && pd.Status == ProjectDepartmentStatus.Active, ct);
            if (!active)
                throw new AppException("Целевой отдел должен быть Active в проекте задачи.");
        }

        if (request.TargetAssigneeId is Guid targetId)
        {
            var inDept = await db.UserDepartments.AnyAsync(
                m => m.UserId == targetId && m.DepartmentId == request.ToDepartmentId && m.IsActive, ct);
            if (!inDept)
                throw new AppException("Целевой исполнитель не состоит в целевом отделе.");
        }

        var sameDept = request.ToDepartmentId == task.DepartmentId;
        var transfer = new TaskTransferRequest
        {
            TaskId = task.Id,
            InitiatorUserId = actorUserId,
            FromDepartmentId = task.DepartmentId,
            ToDepartmentId = request.ToDepartmentId,
            TargetAssigneeId = request.TargetAssigneeId,
            Reason = request.Reason.Trim(),
            Status = TransferRequestStatus.PendingSource,
            CreatedAt = DateTime.UtcNow
        };

        var previousStatus = task.Status;
        task.Status = WorkTaskStatus.TransferPending;

        db.TaskTransferRequests.Add(transfer);
        db.WorkEvents.Add(Event(task.Id, actorUserId, "TransferRequested",
            $"Запрошен перевод {task.DepartmentId} → {request.ToDepartmentId}",
            $"{{\"previousStatus\":\"{previousStatus}\",\"sameDepartment\":{sameDept.ToString().ToLowerInvariant()}}}"));

        await NotifyHeads(task.DepartmentId, "Перенаправление: нужен аппрув источника", task.Title, task.Id, actorUserId, ct);
        await db.SaveChangesAsync(ct);

        // Intra-department: one step — source approve applies immediately via ApproveSource
        return await MapAsync(transfer.Id, ct);
    }

    public async Task<TransferDto> ApproveSourceAsync(Guid transferId, Guid actorUserId, CancellationToken ct = default)
    {
        var actor = await RequireActor(actorUserId, ct);
        var transfer = await LoadTransferAsync(transferId, ct);

        if (transfer.Status != TransferRequestStatus.PendingSource)
            throw new AppException("Ожидается статус PendingSource.");

        EnsureHeadOf(actor, transfer.FromDepartmentId);

        var task = await db.Tasks.FirstAsync(t => t.Id == transfer.TaskId, ct);
        var sameDept = transfer.FromDepartmentId == transfer.ToDepartmentId;

        transfer.SourceReviewedByUserId = actorUserId;
        transfer.SourceReviewedAt = DateTime.UtcNow;

        if (sameDept)
        {
            await ApplyApprovedAsync(transfer, task, actorUserId, ct);
        }
        else
        {
            transfer.Status = TransferRequestStatus.PendingTarget;
            db.WorkEvents.Add(Event(task.Id, actorUserId, "TransferSourceApproved",
                "Источник одобрил перевод, ожидание принимающего"));
            await NotifyHeads(transfer.ToDepartmentId, "Перенаправление: нужен аппрув принимающего", task.Title, task.Id, actorUserId, ct);
            await db.SaveChangesAsync(ct);
        }

        return await MapAsync(transfer.Id, ct);
    }

    public async Task<TransferDto> RejectSourceAsync(Guid transferId, ReviewTransferRequest request, Guid actorUserId, CancellationToken ct = default)
    {
        if (string.IsNullOrWhiteSpace(request.ReviewComment))
            throw new AppException("Комментарий отклонения обязателен.");

        var actor = await RequireActor(actorUserId, ct);
        var transfer = await LoadTransferAsync(transferId, ct);
        if (transfer.Status != TransferRequestStatus.PendingSource)
            throw new AppException("Ожидается статус PendingSource.");

        EnsureHeadOf(actor, transfer.FromDepartmentId);
        await RejectAsync(transfer, actorUserId, request.ReviewComment!, isSource: true, ct);
        return await MapAsync(transfer.Id, ct);
    }

    public async Task<TransferDto> ApproveTargetAsync(Guid transferId, Guid actorUserId, CancellationToken ct = default)
    {
        var actor = await RequireActor(actorUserId, ct);
        var transfer = await LoadTransferAsync(transferId, ct);
        if (transfer.Status != TransferRequestStatus.PendingTarget)
            throw new AppException("Ожидается статус PendingTarget.");

        EnsureHeadOf(actor, transfer.ToDepartmentId);

        transfer.TargetReviewedByUserId = actorUserId;
        transfer.TargetReviewedAt = DateTime.UtcNow;

        var task = await db.Tasks.FirstAsync(t => t.Id == transfer.TaskId, ct);
        await ApplyApprovedAsync(transfer, task, actorUserId, ct);
        return await MapAsync(transfer.Id, ct);
    }

    public async Task<TransferDto> RejectTargetAsync(Guid transferId, ReviewTransferRequest request, Guid actorUserId, CancellationToken ct = default)
    {
        if (string.IsNullOrWhiteSpace(request.ReviewComment))
            throw new AppException("Комментарий отклонения обязателен.");

        var actor = await RequireActor(actorUserId, ct);
        var transfer = await LoadTransferAsync(transferId, ct);
        if (transfer.Status != TransferRequestStatus.PendingTarget)
            throw new AppException("Ожидается статус PendingTarget.");

        EnsureHeadOf(actor, transfer.ToDepartmentId);
        await RejectAsync(transfer, actorUserId, request.ReviewComment!, isSource: false, ct);
        return await MapAsync(transfer.Id, ct);
    }

    public async Task<IReadOnlyList<TransferDto>> GetQueueAsync(Guid actorUserId, CancellationToken ct = default)
    {
        var actor = await RequireActor(actorUserId, ct);
        var headDepts = actor.Roles
            .Where(r => r.Role == SystemRole.DepartmentHead && r.ScopeDepartmentId is not null)
            .Select(r => r.ScopeDepartmentId!.Value)
            .ToHashSet();

        if (actor.IsAdmin)
        {
            var all = await db.TaskTransferRequests
                .Where(t => t.Status == TransferRequestStatus.PendingSource || t.Status == TransferRequestStatus.PendingTarget)
                .Select(t => t.Id)
                .ToListAsync(ct);
            var list = new List<TransferDto>();
            foreach (var id in all)
                list.Add(await MapAsync(id, ct));
            return list;
        }

        var ids = await db.TaskTransferRequests
            .Where(t =>
                (t.Status == TransferRequestStatus.PendingSource && headDepts.Contains(t.FromDepartmentId))
                || (t.Status == TransferRequestStatus.PendingTarget && headDepts.Contains(t.ToDepartmentId)))
            .Select(t => t.Id)
            .ToListAsync(ct);

        var result = new List<TransferDto>();
        foreach (var id in ids)
            result.Add(await MapAsync(id, ct));
        return result;
    }

    private async Task ApplyApprovedAsync(TaskTransferRequest transfer, WorkTask task, Guid actorUserId, CancellationToken ct)
    {
        var from = transfer.FromDepartmentId;
        var to = transfer.ToDepartmentId;

        task.DepartmentId = to;
        task.AssigneeId = transfer.TargetAssigneeId;
        task.Status = transfer.TargetAssigneeId is null ? WorkTaskStatus.Backlog : WorkTaskStatus.Doing;
        task.Source = TaskSource.Transfer;

        transfer.Status = TransferRequestStatus.Approved;
        transfer.CompletedAt = DateTime.UtcNow;

        db.WorkEvents.Add(Event(task.Id, actorUserId, "TransferApproved",
            $"Перевод выполнен {from} → {to}",
            $"{{\"assigneeId\":\"{transfer.TargetAssigneeId}\"}}"));

        if (transfer.TargetAssigneeId is Guid aid)
            await Notify(aid, "Задача перенаправлена вам", task.Title, task.Id, actorUserId, ct);

        await Notify(transfer.InitiatorUserId, "Перенаправление одобрено", task.Title, task.Id, actorUserId, ct);
        await db.SaveChangesAsync(ct);
    }

    private async Task RejectAsync(TaskTransferRequest transfer, Guid actorUserId, string comment, bool isSource, CancellationToken ct)
    {
        var task = await db.Tasks.FirstAsync(t => t.Id == transfer.TaskId, ct);

        if (isSource)
        {
            transfer.SourceReviewComment = comment.Trim();
            transfer.SourceReviewedByUserId = actorUserId;
            transfer.SourceReviewedAt = DateTime.UtcNow;
        }
        else
        {
            transfer.TargetReviewComment = comment.Trim();
            transfer.TargetReviewedByUserId = actorUserId;
            transfer.TargetReviewedAt = DateTime.UtcNow;
        }

        transfer.Status = TransferRequestStatus.Rejected;
        transfer.CompletedAt = DateTime.UtcNow;
        task.Status = WorkTaskStatus.Doing;

        db.WorkEvents.Add(Event(task.Id, actorUserId,
            isSource ? "TransferSourceRejected" : "TransferTargetRejected",
            "Перенаправление отклонено",
            comment));

        await Notify(transfer.InitiatorUserId, "Перенаправление отклонено", comment, task.Id, actorUserId, ct);
        if (!isSource)
            await NotifyHeads(transfer.FromDepartmentId, "Принимающий отклонил перевод", task.Title, task.Id, actorUserId, ct);

        await db.SaveChangesAsync(ct);
    }

    private async Task<TaskTransferRequest> LoadTransferAsync(Guid id, CancellationToken ct) =>
        await db.TaskTransferRequests.FirstOrDefaultAsync(t => t.Id == id, ct)
        ?? throw new AppException("Заявка на перевод не найдена.", 404);

    private async Task<VisibilityActor> RequireActor(Guid userId, CancellationToken ct) =>
        await auth.GetActorAsync(userId, ct) ?? throw new AppException("Пользователь не найден.", 401);

    private void EnsureCanView(WorkTask task, VisibilityActor actor)
    {
        if (!(visibility.CanViewTask(task, actor)
              || visibility.CanViewTask(task, actor, VisibilityContext.MyDay)
              || actor.IsHeadOf(task.DepartmentId)
              || actor.IsAdmin))
            throw new AppException("Нет доступа к задаче.", 403);
    }

    private static void EnsureHeadOf(VisibilityActor actor, Guid departmentId)
    {
        if (!actor.IsHeadOf(departmentId)
            && !AuthorizationGuard.Allows(actor, PermissionKeys.ApproveTransfers, departmentId)
            && !actor.IsAdmin)
            throw new AppException("Требуется роль Head соответствующего отдела.", 403);
    }

    private static WorkEvent Event(Guid taskId, Guid? actorId, string type, string summary, string? payload = null) => new()
    {
        TaskId = taskId,
        ActorUserId = actorId,
        EventType = type,
        Summary = summary,
        PayloadJson = payload,
        OccurredAt = DateTime.UtcNow
    };

    private async Task Notify(Guid userId, string title, string body, Guid? taskId, Guid? actorUserId, CancellationToken ct) =>
        await notifier.NotifyAsync(userId, title, body, taskId, actorUserId, "Transfer", ct);

    private async Task NotifyHeads(Guid departmentId, string title, string body, Guid taskId, Guid? actorUserId, CancellationToken ct)
    {
        var heads = await db.UserRoleAssignments
            .Where(r => r.Role == SystemRole.DepartmentHead && r.ScopeDepartmentId == departmentId && r.RevokedAt == null)
            .Select(r => r.UserId)
            .Distinct()
            .ToListAsync(ct);
        foreach (var id in heads)
            await Notify(id, title, body, taskId, actorUserId, ct);
    }

    private async Task<TransferDto> MapAsync(Guid id, CancellationToken ct)
    {
        var t = await db.TaskTransferRequests
            .AsNoTracking()
            .Include(x => x.FromDepartment)
            .Include(x => x.ToDepartment)
            .Include(x => x.Initiator)
            .FirstAsync(x => x.Id == id, ct);

        return new TransferDto(
            t.Id,
            t.TaskId,
            t.Status.ToString(),
            t.FromDepartmentId,
            t.FromDepartment.Code,
            t.ToDepartmentId,
            t.ToDepartment.Code,
            t.InitiatorUserId,
            t.Initiator.Login,
            t.TargetAssigneeId,
            t.Reason,
            t.SourceReviewComment,
            t.TargetReviewComment,
            t.CreatedAt,
            t.SourceReviewedAt,
            t.TargetReviewedAt,
            t.CompletedAt);
    }
}
