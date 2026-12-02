using Microsoft.EntityFrameworkCore;
using Pm.Application.Auth;
using Pm.Application.Common;
using Pm.Application.Notifications;
using Pm.Application.Tasks;
using Pm.Application.Visibility;
using Pm.Application.Webhooks;
using Pm.Domain.Auth;
using Pm.Domain.Entities;
using Pm.Domain.Enums;
using Pm.Infrastructure.Auth;
using Pm.Infrastructure.Persistence;

namespace Pm.Infrastructure.Tasks;

public sealed class TaskService(
    AppDbContext db,
    IAuthService auth,
    IVisibilityPolicy visibility,
    IUserNotifier notifier,
    IWebhookDispatcher webhooks) : ITaskService
{
    public async Task<TaskDto> GetAsync(Guid taskId, Guid actorUserId, CancellationToken ct = default)
    {
        var actor = await RequireActor(actorUserId, ct);
        var task = await LoadTaskAsync(taskId, ct);
        EnsureCanView(task, actor);
        return await MapAsync(task, actor, ct);
    }

    public async Task<TaskDto> CreateByHeadOrPmAsync(CreateTaskRequest request, Guid actorUserId, CancellationToken ct = default)
    {
        ValidateRequired(request.Title, request.Purpose, request.DoneCriteria);
        var actor = await RequireActor(actorUserId, ct);
        var now = DateTime.UtcNow;
        var priority = request.Priority ?? TaskPriority.P3;

        WorkType workType;
        TaskSource source;
        Guid? projectId = request.ProjectId;

        if (projectId is Guid pid)
        {
            if (!AuthorizationGuard.Allows(actor, PermissionKeys.ManageProjects)
                && !actor.IsHeadOf(request.DepartmentId)
                && !actor.IsAdmin)
                throw new AppException("Создавать проектные задачи может PM или Head отдела.", 403);

            await EnsureProjectDepartmentActive(pid, request.DepartmentId, ct);
            workType = WorkType.Project;
            source = TaskSource.ProjectPlanning;
        }
        else
        {
            if (!actor.IsHeadOf(request.DepartmentId)
                && !AuthorizationGuard.Allows(actor, PermissionKeys.CreateOperationalTasks, request.DepartmentId)
                && !actor.IsAdmin)
                throw new AppException("Операционную задачу отдела создаёт только Head этого отдела.", 403);
            workType = WorkType.Operational;
            source = TaskSource.HeadCreated;
        }

        if (request.AssigneeId is Guid assigneeId)
            await EnsureUserInDepartment(assigneeId, request.DepartmentId, ct);

        var task = new WorkTask
        {
            Title = request.Title.Trim(),
            Purpose = request.Purpose.Trim(),
            DoneCriteria = request.DoneCriteria.Trim(),
            DepartmentId = request.DepartmentId,
            ProjectId = projectId,
            AssigneeId = request.AssigneeId,
            CreatedByUserId = actorUserId,
            WorkType = workType,
            Source = source,
            Priority = priority,
            Status = WorkTaskStatus.Backlog,
            CreatedAt = now,
            DueAt = request.DueAt ?? WorkCalendar.CalculateDueAt(now, priority)
        };

        if (task.AssigneeId is not null)
            task.Status = WorkTaskStatus.Doing;

        if (task.AssigneeId is Guid newAssignee)
            await EnsureWipLimitAsync(newAssignee, task.Id, ct);

        db.Tasks.Add(task);
        AddEvent(task, actorUserId, "Created", $"Создана задача ({source})");
        if (task.AssigneeId is not null)
            AddEvent(task, actorUserId, "Assigned", $"Назначен {task.AssigneeId}");

        await NotifyHeadsOnRequestIfNeeded(task, ct);
        if (task.AssigneeId is Guid aid)
            await Notify(aid, "Назначена задача", task.Title, task.Id, actorUserId, "Assignment", ct);

        await db.SaveChangesAsync(ct);
        return await GetAsync(task.Id, actorUserId, ct);
    }

    public async Task<TaskDto> CreateDepartmentRequestAsync(DepartmentRequestDto request, Guid actorUserId, CancellationToken ct = default)
    {
        ValidateRequired(request.Title, request.Purpose, request.DoneCriteria ?? "Выполнено по согласованию с заказчиком");
        var actor = await RequireActor(actorUserId, ct);

        if (!await db.Departments.AnyAsync(d => d.Id == request.DepartmentId && d.IsActive, ct))
            throw new AppException("Отдел не найден.", 404);

        var now = DateTime.UtcNow;
        var priority = request.Priority ?? TaskPriority.P3;
        var task = new WorkTask
        {
            Title = request.Title.Trim(),
            Purpose = request.Purpose.Trim(),
            DoneCriteria = (request.DoneCriteria ?? "Выполнено по согласованию с заказчиком").Trim(),
            DepartmentId = request.DepartmentId,
            RequesterUserId = actorUserId,
            CreatedByUserId = actorUserId,
            WorkType = WorkType.Operational,
            Source = TaskSource.DepartmentRequest,
            Priority = priority,
            Status = WorkTaskStatus.Backlog,
            CreatedAt = now,
            DueAt = request.DueAt ?? WorkCalendar.CalculateDueAt(now, priority)
        };

        db.Tasks.Add(task);
        AddEvent(task, actorUserId, "Created", "Заявка в отдел");
        await NotifyHeads(request.DepartmentId, "Новая заявка в отдел", task.Title, task.Id, actorUserId, "Assignment", ct);
        await db.SaveChangesAsync(ct);
        return await GetAsync(task.Id, actorUserId, ct);
    }

    public async Task<TaskDto> CreateSubtaskAsync(Guid parentTaskId, CreateSubtaskRequest request, Guid actorUserId, CancellationToken ct = default)
    {
        ValidateRequired(request.Title, request.Purpose, request.DoneCriteria);
        var actor = await RequireActor(actorUserId, ct);
        var parent = await LoadTaskAsync(parentTaskId, ct);
        EnsureCanView(parent, actor);

        var canCreate =
            actor.IsAdmin
            || actor.IsHeadOf(parent.DepartmentId)
            || (AuthorizationGuard.Allows(actor, PermissionKeys.ManageProjects) && parent.ProjectId is not null)
            || parent.AssigneeId == actorUserId;

        if (!canCreate)
            throw new AppException("Подзадачу может создать исполнитель родителя, Head или PM.", 403);

        var depth = await GetDepthAsync(parent, ct) + 1;
        var maxDepth = await GetMaxDepthAsync(ct);
        if (depth > maxDepth)
            throw new AppException($"Превышена глубина подзадач (макс. {maxDepth}).");

        var now = DateTime.UtcNow;
        var priority = request.Priority ?? parent.Priority;
        var task = new WorkTask
        {
            Title = request.Title.Trim(),
            Purpose = request.Purpose.Trim(),
            DoneCriteria = request.DoneCriteria.Trim(),
            DepartmentId = parent.DepartmentId,
            ProjectId = parent.ProjectId,
            ParentTaskId = parent.Id,
            AssigneeId = request.AssigneeId ?? actorUserId,
            CreatedByUserId = actorUserId,
            WorkType = parent.WorkType,
            Source = parent.Source,
            Priority = priority,
            Status = WorkTaskStatus.Doing,
            CreatedAt = now,
            DueAt = request.DueAt ?? WorkCalendar.CalculateDueAt(now, priority)
        };

        await EnsureWipLimitAsync(task.AssigneeId!.Value, task.Id, ct);

        db.Tasks.Add(task);
        AddEvent(task, actorUserId, "Created", $"Подзадача к {parent.Id} (depth={depth})");
        await db.SaveChangesAsync(ct);
        return await GetAsync(task.Id, actorUserId, ct);
    }

    public async Task<IReadOnlyList<TaskDto>> GetSubtasksAsync(Guid parentTaskId, Guid actorUserId, CancellationToken ct = default)
    {
        var actor = await RequireActor(actorUserId, ct);
        var parent = await LoadTaskAsync(parentTaskId, ct);
        EnsureCanView(parent, actor);

        var children = await db.Tasks.AsNoTracking()
            .Include(t => t.Assignee)
            .Include(t => t.Department)
            .Include(t => t.Artifacts)
            .Include(t => t.Effect)
            .Where(t => t.ParentTaskId == parentTaskId)
            .OrderBy(t => t.CreatedAt)
            .ToListAsync(ct);

        var visible = children
            .Where(t => visibility.CanViewTask(t, actor) || visibility.CanViewTask(t, actor, VisibilityContext.MyDay))
            .ToList();

        var result = new List<TaskDto>();
        foreach (var t in visible)
            result.Add(await MapAsync(t, actor, ct));
        return result;
    }

    public async Task<TaskDto> ClaimFromBacklogAsync(Guid taskId, Guid actorUserId, CancellationToken ct = default)
    {
        var actor = await RequireActor(actorUserId, ct);
        var task = await LoadTaskAsync(taskId, ct);

        if (!actor.IsSpecialistIn(task.DepartmentId)
            && !AuthorizationGuard.Allows(actor, PermissionKeys.ClaimFromBacklog, task.DepartmentId)
            && !actor.IsAdmin)
            throw new AppException("Взять из backlog может Specialist этого отдела.", 403);

        if (task.AssigneeId is not null)
            throw new AppException("Задача уже назначена.");

        if (task.Status is not (WorkTaskStatus.Backlog or WorkTaskStatus.Rejected))
            throw new AppException("Claim доступен только для Backlog/Rejected.");

        task.AssigneeId = actorUserId;
        if (task.Status == WorkTaskStatus.Rejected)
            task.ReviewComment = null;
        task.Status = WorkTaskStatus.Doing;

        await EnsureWipLimitAsync(actorUserId, task.Id, ct);

        AddEvent(task, actorUserId, "Claimed", "Взята из backlog");
        await db.SaveChangesAsync(ct);
        return await GetAsync(task.Id, actorUserId, ct);
    }

    public async Task<TaskDto> AssignAsync(Guid taskId, AssignTaskRequest request, Guid actorUserId, CancellationToken ct = default)
    {
        var actor = await RequireActor(actorUserId, ct);
        var task = await LoadTaskAsync(taskId, ct);

        if (!actor.IsHeadOf(task.DepartmentId)
            && !AuthorizationGuard.Allows(actor, PermissionKeys.AssignTasks, task.DepartmentId)
            && !actor.IsAdmin)
            throw new AppException("Назначает только Head отдела.", 403);

        await EnsureUserInDepartment(request.AssigneeId, task.DepartmentId, ct);
        task.AssigneeId = request.AssigneeId;
        if (task.Status is WorkTaskStatus.Backlog or WorkTaskStatus.Rejected)
            task.Status = WorkTaskStatus.Doing;

        await EnsureWipLimitAsync(request.AssigneeId, task.Id, ct);

        AddEvent(task, actorUserId, "Assigned", $"Назначен {request.AssigneeId}");
        await Notify(request.AssigneeId, "Назначена задача", task.Title, task.Id, actorUserId, "Assignment", ct);
        await db.SaveChangesAsync(ct);
        return await GetAsync(task.Id, actorUserId, ct);
    }

    public async Task<TaskDto> TransitionAsync(Guid taskId, TransitionTaskRequest request, Guid actorUserId, CancellationToken ct = default)
    {
        var actor = await RequireActor(actorUserId, ct);
        var task = await LoadTaskAsync(taskId, ct);
        EnsureCanMutate(task, actor);

        if (request.ToStatus == WorkTaskStatus.Done)
            throw new AppException("Для закрытия используйте POST /tasks/{id}/close.");

        if (request.ToStatus == WorkTaskStatus.Rejected)
            throw new AppException("Для отклонения заявки используйте POST /tasks/{id}/reject.");

        TaskWorkflow.EnsureCanTransition(task.Status, request.ToStatus);
        var from = task.Status;
        task.Status = request.ToStatus;
        AddEvent(task, actorUserId, "StatusChanged", $"{from} → {request.ToStatus}", request.Comment);

        if (request.ToStatus == WorkTaskStatus.Review)
        {
            await NotifyHeads(task.DepartmentId, "Задача на проверке", task.Title, task.Id, actorUserId, "Review", ct);
            webhooks.DispatchTaskEvent("Review", task.Id, task.Title, task.Status.ToString(), task.ProjectId, task.DepartmentId);
        }
        else if (request.ToStatus == WorkTaskStatus.Blocked)
        {
            await NotifyHeads(task.DepartmentId, "Задача заблокирована", task.Title, task.Id, actorUserId, "Blocked", ct);
            if (task.AssigneeId is Guid assigneeId)
                await Notify(assigneeId, "Задача заблокирована", task.Title, task.Id, actorUserId, "Blocked", ct);
        }

        await db.SaveChangesAsync(ct);
        return await GetAsync(task.Id, actorUserId, ct);
    }

    public async Task<TaskDto> CloseAsync(Guid taskId, CloseTaskRequest request, Guid actorUserId, CancellationToken ct = default)
    {
        if (string.IsNullOrWhiteSpace(request.EffectSummary))
            throw new AppException("Нужен эффект (Effect).");

        var actor = await RequireActor(actorUserId, ct);
        var task = await LoadTaskAsync(taskId, ct);
        EnsureCanMutate(task, actor);

        if (task.Status == WorkTaskStatus.Done)
            throw new AppException("Задача уже закрыта.");

        var openChildren = await db.Tasks.CountAsync(
            t => t.ParentTaskId == task.Id && t.Status != WorkTaskStatus.Done && t.Status != WorkTaskStatus.Rejected, ct);
        if (openChildren > 0)
            throw new AppException("Нельзя закрыть родителя, пока есть открытые подзадачи.");

        var hasUrl = !string.IsNullOrWhiteSpace(request.ArtifactUrl);
        if (hasUrl)
        {
            db.Artifacts.Add(new Artifact
            {
                TaskId = task.Id,
                Kind = ArtifactKind.Url,
                Url = request.ArtifactUrl!.Trim(),
                UploadedByUserId = actorUserId,
                UploadedAt = DateTime.UtcNow,
                StorageState = ArtifactStorageState.Active
            });
        }
        else if (request.ArtifactId is Guid artifactId)
        {
            var artifact = task.Artifacts.FirstOrDefault(a => a.Id == artifactId)
                           ?? await db.Artifacts.FirstOrDefaultAsync(a => a.Id == artifactId && a.TaskId == task.Id, ct);
            if (artifact is null || artifact.StorageState == ArtifactStorageState.Deleted)
                throw new AppException("Указанный артефакт не найден у задачи.", 404);
        }
        else
        {
            var existing = task.Artifacts.Any(a =>
                a.StorageState != ArtifactStorageState.Deleted
                && (a.Kind == ArtifactKind.Url || a.Kind == ArtifactKind.File));
            if (!existing)
                throw new AppException(
                    "Для Done нужен артефакт: загрузите файл (≤20 МБ) или укажите URL. Файлы больше 20 МБ — только как ссылка.");
        }

        var completedLocal = request.CompletedAtLocal ?? DateTime.Now;
        var completedUtc = completedLocal.Kind == DateTimeKind.Utc
            ? completedLocal
            : DateTime.SpecifyKind(completedLocal, DateTimeKind.Local).ToUniversalTime();

        task.Status = WorkTaskStatus.Done;
        task.CompletedAt = completedUtc;
        task.CompletedOvertime = WorkCalendar.IsCompletedOvertime(completedLocal);

        if (task.Effect is null)
        {
            db.Effects.Add(new Effect
            {
                TaskId = task.Id,
                Summary = request.EffectSummary.Trim(),
                RecordedAt = DateTime.UtcNow,
                RecordedByUserId = actorUserId
            });
        }
        else
        {
            task.Effect.Summary = request.EffectSummary.Trim();
            task.Effect.RecordedAt = DateTime.UtcNow;
            task.Effect.RecordedByUserId = actorUserId;
        }

        var overtimeNote = task.CompletedOvertime ? " (Выполнено сверхурочно)" : "";
        AddEvent(task, actorUserId, "Done", $"Закрыта с артефактом{overtimeNote}");

        if (task.RequesterUserId is Guid requesterId)
            await Notify(requesterId, "Заявка выполнена", task.Title, task.Id, actorUserId, "Done", ct);

        if (task.ProjectId is Guid projectId)
            await NotifyProjectManagers("Задача проекта закрыта", task.Title, actorUserId, ct);

        await db.SaveChangesAsync(ct);
        webhooks.DispatchTaskEvent("Done", task.Id, task.Title, task.Status.ToString(), task.ProjectId, task.DepartmentId);
        return await GetAsync(task.Id, actorUserId, ct);
    }

    public async Task<TaskDto> RejectRequestAsync(Guid taskId, RejectRequestDto request, Guid actorUserId, CancellationToken ct = default)
    {
        if (string.IsNullOrWhiteSpace(request.ReviewComment))
            throw new AppException("Комментарий отклонения обязателен.");

        var actor = await RequireActor(actorUserId, ct);
        var task = await LoadTaskAsync(taskId, ct);

        if (!actor.IsHeadOf(task.DepartmentId)
            && !AuthorizationGuard.Allows(actor, PermissionKeys.MutateTasks, task.DepartmentId)
            && !actor.IsAdmin)
            throw new AppException("Отклоняет заявку Head отдела.", 403);

        if (task.Source != TaskSource.DepartmentRequest)
            throw new AppException("Отклонение применимо к заявкам в отдел.");

        if (task.Status is not WorkTaskStatus.Backlog || task.AssigneeId is not null)
            throw new AppException("Отклонить можно только неназначенную заявку в Backlog.");

        task.Status = WorkTaskStatus.Rejected;
        task.ReviewComment = request.ReviewComment.Trim();
        AddEvent(task, actorUserId, "Rejected", "Заявка отклонена", request.ReviewComment);

        if (task.RequesterUserId is Guid requesterId)
            await Notify(requesterId, "Заявка отклонена", task.Title, task.Id, actorUserId, "Rejection", ct);

        await db.SaveChangesAsync(ct);
        return await GetAsync(task.Id, actorUserId, ct);
    }

    public async Task<TaskDto> UpdateScheduleAsync(
        Guid taskId, UpdateTaskScheduleRequest request, Guid actorUserId, CancellationToken ct = default)
    {
        var actor = await RequireActor(actorUserId, ct);
        var task = await LoadTaskAsync(taskId, ct);
        EnsureCanView(task, actor);

        if (task.ProjectId is null)
            throw new AppException("Расписание задаётся только для проектных задач.", 400);

        if (!AuthorizationGuard.Allows(actor, PermissionKeys.ManageProjects)
            && !actor.IsHeadOf(task.DepartmentId)
            && !actor.IsAdmin)
            throw new AppException("Расписание меняет PM или Head отдела.", 403);

        if (request.PlannedStart is DateTime ps)
            task.PlannedStart = DateTime.SpecifyKind(ps.Date, DateTimeKind.Utc);
        if (request.PlannedEnd is DateTime pe)
            task.PlannedEnd = DateTime.SpecifyKind(pe.Date, DateTimeKind.Utc);

        if (task.PlannedStart is DateTime s && task.PlannedEnd is DateTime e && e < s)
            throw new AppException("PlannedEnd не может быть раньше PlannedStart.");

        AddEvent(task, actorUserId, "ScheduleUpdated", "Обновлены плановые даты");
        await db.SaveChangesAsync(ct);
        return await GetAsync(task.Id, actorUserId, ct);
    }

    public async Task<IReadOnlyList<TaskDto>> GetMyRequestsAsync(Guid actorUserId, CancellationToken ct = default)
    {
        var actor = await RequireActor(actorUserId, ct);
        var tasks = await db.Tasks
            .AsNoTracking()
            .Include(t => t.Department)
            .Include(t => t.Assignee)
            .Include(t => t.Artifacts)
            .Include(t => t.Effect)
            .Where(t => t.RequesterUserId == actorUserId)
            .OrderByDescending(t => t.CreatedAt)
            .ToListAsync(ct);

        var result = new List<TaskDto>();
        foreach (var t in tasks)
            result.Add(await MapAsync(t, actor, ct));
        return result;
    }

    private async Task<VisibilityActor> RequireActor(Guid userId, CancellationToken ct)
    {
        var actor = await auth.GetActorAsync(userId, ct);
        return actor ?? throw new AppException("Пользователь не найден.", 401);
    }

    private async Task<WorkTask> LoadTaskAsync(Guid taskId, CancellationToken ct)
    {
        var task = await db.Tasks
            .Include(t => t.Department)
            .Include(t => t.Assignee)
            .Include(t => t.Artifacts)
            .Include(t => t.Effect)
            .Include(t => t.ParentTask)
            .FirstOrDefaultAsync(t => t.Id == taskId, ct);

        return task ?? throw new AppException("Задача не найдена.", 404);
    }

    private void EnsureCanView(WorkTask task, VisibilityActor actor)
    {
        var ok = visibility.CanViewTask(task, actor, VisibilityContext.Board)
                 || visibility.CanViewTask(task, actor, VisibilityContext.MyDay)
                 || visibility.CanViewTask(task, actor, VisibilityContext.MyRequests)
                 || (AuthorizationGuard.Allows(actor, PermissionKeys.ManageProjects) && task.ProjectId is not null);

        if (!ok)
            throw new AppException("Нет доступа к задаче.", 403);
    }

    private void EnsureCanMutate(WorkTask task, VisibilityActor actor)
    {
        if (actor.IsAdmin || actor.IsHeadOf(task.DepartmentId))
            return;

        if (task.AssigneeId == actor.UserId)
            return;

        if (AuthorizationGuard.Allows(actor, PermissionKeys.MutateTasks, task.DepartmentId))
            return;

        if (AuthorizationGuard.Allows(actor, PermissionKeys.ManageProjects) && task.ProjectId is not null)
            return;

        throw new AppException("Недостаточно прав для изменения задачи.", 403);
    }

    private static bool IsDirectorOnly(VisibilityActor actor) =>
        (actor.HasGlobalRole(SystemRole.Director) || AuthorizationGuard.Allows(actor, PermissionKeys.ViewOrgReports))
        && !actor.IsAdmin
        && !AuthorizationGuard.Allows(actor, PermissionKeys.ManageProjects)
        && !actor.Roles.Any(r => r.Role is SystemRole.DepartmentHead or SystemRole.Specialist);

    private async Task EnsureProjectDepartmentActive(Guid projectId, Guid departmentId, CancellationToken ct)
    {
        var ok = await db.ProjectDepartments.AnyAsync(
            pd => pd.ProjectId == projectId
                  && pd.DepartmentId == departmentId
                  && pd.Status == ProjectDepartmentStatus.Active, ct);
        if (!ok)
            throw new AppException("Отдел не является Active-участником проекта.");
    }

    private async Task EnsureUserInDepartment(Guid userId, Guid departmentId, CancellationToken ct)
    {
        var isMember = await db.UserDepartments.AnyAsync(
            m => m.UserId == userId && m.DepartmentId == departmentId && m.IsActive, ct);
        if (isMember) return;

        var now = DateTime.UtcNow;
        var isHead = await db.UserRoleAssignments.AnyAsync(
            r => r.UserId == userId
                 && r.Role == SystemRole.DepartmentHead
                 && r.ScopeDepartmentId == departmentId
                 && r.RevokedAt == null
                 && r.ValidFrom <= now
                 && (r.ValidTo == null || r.ValidTo >= now),
            ct);
        if (isHead) return;

        throw new AppException("Исполнитель не состоит в отделе задачи.");
    }

    private async Task<int> GetDepthAsync(WorkTask task, CancellationToken ct)
    {
        var depth = 0;
        var current = task;
        while (current.ParentTaskId is Guid parentId)
        {
            depth++;
            current = await db.Tasks.AsNoTracking().FirstAsync(t => t.Id == parentId, ct);
            if (depth > 50) break;
        }
        return depth;
    }

    private async Task<int> GetMaxDepthAsync(CancellationToken ct)
    {
        var policies = await db.SystemPolicies.AsNoTracking()
            .ToDictionaryAsync(p => p.Key, p => p.Value, ct);
        return WorkCalendar.GetMaxSubtaskDepth(policies);
    }

    private async Task EnsureWipLimitAsync(Guid assigneeId, Guid taskIdBeingAssigned, CancellationToken ct)
    {
        var policies = await db.SystemPolicies.AsNoTracking()
            .ToDictionaryAsync(p => p.Key, p => p.Value, ct);
        if (!policies.TryGetValue("SpecialistWipLimit", out var raw) || !int.TryParse(raw, out var limit) || limit <= 0)
            limit = 25;

        var open = await db.Tasks.CountAsync(t =>
            t.AssigneeId == assigneeId
            && t.Id != taskIdBeingAssigned
            && t.Status != WorkTaskStatus.Done
            && t.Status != WorkTaskStatus.Rejected, ct);

        if (open >= limit)
            throw new AppException($"Превышен WIP-лимит ({limit} открытых задач). Закройте или переназначьте другие задачи.", 409);
    }

    private async Task<int?> GetDescendantDonePercentAsync(Guid taskId, CancellationToken ct)
    {
        var queue = new Queue<Guid>();
        queue.Enqueue(taskId);
        var descendants = new List<WorkTaskStatus>();

        while (queue.Count > 0)
        {
            var id = queue.Dequeue();
            var kids = await db.Tasks.AsNoTracking()
                .Where(t => t.ParentTaskId == id)
                .Select(t => new { t.Id, t.Status })
                .ToListAsync(ct);
            foreach (var kid in kids)
            {
                descendants.Add(kid.Status);
                queue.Enqueue(kid.Id);
            }
        }

        if (descendants.Count == 0)
            return null;

        var done = descendants.Count(s => s is WorkTaskStatus.Done or WorkTaskStatus.Rejected);
        return (int)Math.Round(100.0 * done / descendants.Count);
    }

    private void AddEvent(WorkTask task, Guid? actorId, string type, string summary, string? payload = null)
    {
        db.WorkEvents.Add(new WorkEvent
        {
            Task = task,
            ActorUserId = actorId,
            EventType = type,
            Summary = summary,
            PayloadJson = payload,
            OccurredAt = DateTime.UtcNow
        });
    }

    private async Task Notify(
        Guid userId,
        string title,
        string body,
        Guid? taskId,
        Guid? actorUserId,
        string sourceKind,
        CancellationToken ct) =>
        await notifier.NotifyAsync(userId, title, body, taskId, actorUserId, sourceKind, ct);

    private async Task NotifyHeads(
        Guid departmentId,
        string title,
        string body,
        Guid taskId,
        Guid? actorUserId,
        string sourceKind,
        CancellationToken ct)
    {
        var headIds = await db.UserRoleAssignments
            .Where(r => r.Role == SystemRole.DepartmentHead
                        && r.ScopeDepartmentId == departmentId
                        && r.RevokedAt == null)
            .Select(r => r.UserId)
            .Distinct()
            .ToListAsync(ct);

        foreach (var id in headIds)
            await Notify(id, title, body, taskId, actorUserId, sourceKind, ct);
    }

    private async Task NotifyProjectManagers(
        string title,
        string body,
        Guid? actorUserId,
        CancellationToken ct)
    {
        var pmIds = await db.UserRoleAssignments
            .Where(r => r.Role == SystemRole.ProjectManager && r.RevokedAt == null && r.ScopeDepartmentId == null)
            .Select(r => r.UserId)
            .Distinct()
            .ToListAsync(ct);

        foreach (var id in pmIds)
            await Notify(id, title, body, null, actorUserId, "Project", ct);
    }

    private Task NotifyHeadsOnRequestIfNeeded(WorkTask task, CancellationToken ct)
    {
        if (task.Source != TaskSource.DepartmentRequest || task.AssigneeId is not null)
            return Task.CompletedTask;
        return NotifyHeads(task.DepartmentId, "Новая заявка в отдел", task.Title, task.Id, task.CreatedByUserId, "Assignment", ct);
    }

    private async Task<TaskDto> MapAsync(WorkTask task, VisibilityActor actor, CancellationToken ct)
    {
        var depth = await GetDepthAsync(task, ct);
        var progress = await GetDescendantDonePercentAsync(task.Id, ct);
        var flags = ComputeActionFlags(task, actor);
        return new TaskDto(
            task.Id,
            task.Title,
            task.Purpose,
            task.DoneCriteria,
            task.Status.ToString(),
            task.Priority.ToString(),
            task.WorkType.ToString(),
            task.Source.ToString(),
            task.DepartmentId,
            task.Department?.Code,
            task.ProjectId,
            task.ParentTaskId,
            task.AssigneeId,
            task.Assignee?.Login,
            task.RequesterUserId,
            task.CreatedAt,
            task.DueAt,
            task.CompletedAt,
            task.CompletedOvertime,
            task.ReviewComment,
            depth,
            progress,
            task.Artifacts.Select(a => new ArtifactDto(
                a.Id, a.Kind.ToString(), a.Url, a.FileName, a.StorageState.ToString(), a.SizeBytes, a.ContentType)).ToList(),
            task.Effect is null ? null : new EffectDto(task.Effect.Id, task.Effect.Summary, task.Effect.RecordedAt),
            flags.CanMutate,
            flags.CanAssign,
            flags.CanClose,
            flags.CanTransfer,
            flags.CanComment,
            flags.CanClaim,
            flags.CanReject,
            flags.CanAddSubtask);
    }

    private (bool CanMutate, bool CanAssign, bool CanClose, bool CanTransfer, bool CanComment, bool CanClaim, bool CanReject, bool CanAddSubtask)
        ComputeActionFlags(WorkTask task, VisibilityActor actor)
    {
        if (IsDirectorOnly(actor))
            return (false, false, false, false, CanViewTask(task, actor), false, false, false);

        var isAdmin = actor.IsAdmin;
        var isHead = actor.IsHeadOf(task.DepartmentId);
        var isAssignee = task.AssigneeId == actor.UserId;
        var isPmOnProject = AuthorizationGuard.Allows(actor, PermissionKeys.ManageProjects) && task.ProjectId is not null;
        var closed = task.Status is WorkTaskStatus.Done or WorkTaskStatus.Rejected;

        var canMutate = isAdmin || isHead || isAssignee || isPmOnProject;
        var canAssign = isAdmin || isHead;
        var canClose = canMutate && !closed;
        var canTransfer = !closed && (isAdmin || isHead || isAssignee);
        var canComment = CanViewTask(task, actor);
        var canClaim = !closed
                       && task.AssigneeId is null
                       && task.Status == WorkTaskStatus.Backlog
                       && actor.IsSpecialistIn(task.DepartmentId);
        var canReject = isHead
                        && task.Source == TaskSource.DepartmentRequest
                        && task.Status == WorkTaskStatus.Backlog;
        var canAddSubtask = canMutate && !closed;

        return (canMutate, canAssign, canClose, canTransfer, canComment, canClaim, canReject, canAddSubtask);
    }

    private bool CanViewTask(WorkTask task, VisibilityActor actor) =>
        visibility.CanViewTask(task, actor, VisibilityContext.Board)
        || visibility.CanViewTask(task, actor, VisibilityContext.MyDay)
        || visibility.CanViewTask(task, actor, VisibilityContext.MyRequests)
        || (AuthorizationGuard.Allows(actor, PermissionKeys.ManageProjects) && task.ProjectId is not null);

    private static void ValidateRequired(string title, string purpose, string doneCriteria)
    {
        if (string.IsNullOrWhiteSpace(title))
            throw new AppException("Title обязателен.");
        if (string.IsNullOrWhiteSpace(purpose))
            throw new AppException("Purpose обязателен.");
        if (string.IsNullOrWhiteSpace(doneCriteria))
            throw new AppException("DoneCriteria обязателен.");
    }
}
