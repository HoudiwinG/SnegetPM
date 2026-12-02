using Microsoft.EntityFrameworkCore;
using Pm.Application.Auth;
using Pm.Application.Common;
using Pm.Application.Notifications;
using Pm.Application.Projects;
using Pm.Application.Visibility;
using Pm.Domain.Auth;
using Pm.Domain.Entities;
using Pm.Domain.Enums;
using Pm.Infrastructure.Auth;
using Pm.Infrastructure.Persistence;
using Pm.Infrastructure.Storage;

namespace Pm.Infrastructure.Projects;

public sealed class ProjectService(
    AppDbContext db,
    IAuthService auth,
    IVisibilityPolicy visibility,
    IUserNotifier notifier,
    IFileStorage storage) : IProjectService
{
    public async Task<ProjectDto> CreateAsync(CreateProjectRequest request, Guid actorUserId, CancellationToken ct = default)
    {
        if (string.IsNullOrWhiteSpace(request.Title))
            throw new AppException("Title обязателен.");

        var actor = await RequireActor(actorUserId, ct);
        if (!AuthorizationGuard.Allows(actor, PermissionKeys.ManageProjects) && !actor.IsAdmin)
            throw new AppException("Проект создаёт только PM.", 403);

        ValidateDates(request.StartAt, request.DueAt);

        var project = new Project
        {
            Title = request.Title.Trim(),
            Description = request.Description,
            PortfolioId = request.PortfolioId,
            CreatedByUserId = actorUserId,
            CreatedAt = DateTime.UtcNow,
            RagStatus = RagStatus.Green,
            StartAt = NormalizeDate(request.StartAt),
            DueAt = NormalizeDate(request.DueAt),
            IsActive = true
        };
        db.Projects.Add(project);
        await db.SaveChangesAsync(ct);
        return await MapAsync(project.Id, ct);
    }

    public async Task<ProjectDto> GetAsync(Guid projectId, Guid actorUserId, CancellationToken ct = default)
    {
        var actor = await RequireActor(actorUserId, ct);
        var project = await LoadAsync(projectId, ct);
        EnsureCanView(project, actor);
        return await MapAsync(projectId, ct);
    }

    public async Task<IReadOnlyList<ProjectDto>> ListAsync(Guid actorUserId, CancellationToken ct = default)
    {
        var actor = await RequireActor(actorUserId, ct);
        var ids = await db.Projects.AsNoTracking().Where(p => p.IsActive).Select(p => p.Id).ToListAsync(ct);
        var result = new List<ProjectDto>();
        var isHeadAnywhere = actor.Roles.Any(r => r.Role == SystemRole.DepartmentHead && r.ScopeDepartmentId is not null);

        foreach (var id in ids)
        {
            var p = await LoadAsync(id, ct);
            if (AuthorizationGuard.Allows(actor, PermissionKeys.ManageProjects)
                || actor.IsAdmin
                || actor.HasGlobalRole(SystemRole.Director)
                || AuthorizationGuard.Allows(actor, PermissionKeys.ViewAllProjects)
                || AuthorizationGuard.Allows(actor, PermissionKeys.ViewOrgReports))
            {
                result.Add(await MapAsync(id, ct));
                continue;
            }

            var linked = p.Departments.Any(d =>
                (d.Status is ProjectDepartmentStatus.Active or ProjectDepartmentStatus.Invited)
                && (actor.IsHeadOf(d.DepartmentId) || actor.IsSpecialistIn(d.DepartmentId)));

            // Head видит каталог для join; Specialist — только связанные
            if (linked || isHeadAnywhere)
                result.Add(await MapAsync(id, ct));
        }
        return result;
    }

    public async Task<ProjectDto> InviteDepartmentAsync(Guid projectId, InviteDepartmentRequest request, Guid actorUserId, CancellationToken ct = default)
    {
        var actor = await RequireActor(actorUserId, ct);
        if (!AuthorizationGuard.Allows(actor, PermissionKeys.ManageProjects) && !actor.IsAdmin)
            throw new AppException("Приглашает только PM.", 403);

        _ = await LoadAsync(projectId, ct);
        if (!await db.Departments.AnyAsync(d => d.Id == request.DepartmentId && d.IsActive, ct))
            throw new AppException("Отдел не найден.", 404);

        var existing = await db.ProjectDepartments.FirstOrDefaultAsync(
            pd => pd.ProjectId == projectId && pd.DepartmentId == request.DepartmentId, ct);

        if (existing is null)
        {
            db.ProjectDepartments.Add(new ProjectDepartment
            {
                ProjectId = projectId,
                DepartmentId = request.DepartmentId,
                Status = ProjectDepartmentStatus.Invited,
                RequestedByUserId = actorUserId
            });
        }
        else if (existing.Status == ProjectDepartmentStatus.Left)
        {
            existing.Status = ProjectDepartmentStatus.Invited;
            existing.RequestedByUserId = actorUserId;
            existing.JoinedAt = null;
        }
        else
            throw new AppException($"Отдел уже в статусе {existing.Status}.");

        await NotifyHeads(request.DepartmentId, "Приглашение в проект", projectId.ToString(), null, actorUserId, ct);
        await db.SaveChangesAsync(ct);
        return await MapAsync(projectId, ct);
    }

    public async Task<ProjectDto> AcceptInviteAsync(Guid projectId, Guid departmentId, Guid actorUserId, CancellationToken ct = default)
    {
        var actor = await RequireActor(actorUserId, ct);
        EnsureHead(actor, departmentId);
        var link = await GetLinkAsync(projectId, departmentId, ct);
        if (link.Status != ProjectDepartmentStatus.Invited)
            throw new AppException("Нет приглашения для принятия.");
        if (await ResolvePendingKindAsync(link, ct) != "Invite")
            throw new AppException("Это запрос join: ждите решения PM (не приглашение).");

        link.Status = ProjectDepartmentStatus.Active;
        link.JoinedAt = DateTime.UtcNow;
        await db.SaveChangesAsync(ct);
        return await MapAsync(projectId, ct);
    }

    public async Task<ProjectDto> RejectInviteAsync(Guid projectId, Guid departmentId, Guid actorUserId, CancellationToken ct = default)
    {
        var actor = await RequireActor(actorUserId, ct);
        EnsureHead(actor, departmentId);
        var link = await GetLinkAsync(projectId, departmentId, ct);
        if (link.Status != ProjectDepartmentStatus.Invited)
            throw new AppException("Нет приглашения для отклонения.");
        if (await ResolvePendingKindAsync(link, ct) != "Invite")
            throw new AppException("Это запрос join: отменить может только PM.");

        link.Status = ProjectDepartmentStatus.Left;
        await db.SaveChangesAsync(ct);
        return await MapAsync(projectId, ct);
    }

    public async Task<ProjectDto> RequestJoinAsync(Guid projectId, Guid departmentId, Guid actorUserId, CancellationToken ct = default)
    {
        var actor = await RequireActor(actorUserId, ct);
        EnsureHead(actor, departmentId);
        _ = await LoadAsync(projectId, ct);

        var existing = await db.ProjectDepartments.FirstOrDefaultAsync(
            pd => pd.ProjectId == projectId && pd.DepartmentId == departmentId, ct);

        if (existing is null)
        {
            db.ProjectDepartments.Add(new ProjectDepartment
            {
                ProjectId = projectId,
                DepartmentId = departmentId,
                Status = ProjectDepartmentStatus.Invited,
                RequestedByUserId = actorUserId
            });
        }
        else if (existing.Status == ProjectDepartmentStatus.Left)
        {
            existing.Status = ProjectDepartmentStatus.Invited;
            existing.RequestedByUserId = actorUserId;
        }
        else
            throw new AppException($"Уже в статусе {existing.Status}.");

        await NotifyProjectManagers("Запрос на вступление в проект", $"Отдел {departmentId} запросил участие", actorUserId, ct);
        await db.SaveChangesAsync(ct);
        return await MapAsync(projectId, ct);
    }

    public async Task<ProjectDto> ApproveJoinAsync(Guid projectId, Guid departmentId, Guid actorUserId, CancellationToken ct = default)
    {
        var actor = await RequireActor(actorUserId, ct);
        if (!AuthorizationGuard.Allows(actor, PermissionKeys.ManageProjects) && !actor.IsAdmin)
            throw new AppException("Join одобряет PM.", 403);

        var link = await GetLinkAsync(projectId, departmentId, ct);
        if (link.Status != ProjectDepartmentStatus.Invited)
            throw new AppException("Нет ожидающего join/invite.");
        if (await ResolvePendingKindAsync(link, ct) != "JoinRequest")
            throw new AppException("Это приглашение PM: принять должен Head отдела.");

        link.Status = ProjectDepartmentStatus.Active;
        link.JoinedAt = DateTime.UtcNow;
        await db.SaveChangesAsync(ct);
        return await MapAsync(projectId, ct);
    }

    public async Task<ProjectDto> RejectJoinAsync(Guid projectId, Guid departmentId, Guid actorUserId, CancellationToken ct = default)
    {
        var actor = await RequireActor(actorUserId, ct);
        if (!AuthorizationGuard.Allows(actor, PermissionKeys.ManageProjects) && !actor.IsAdmin)
            throw new AppException("Join отклоняет PM.", 403);

        var link = await GetLinkAsync(projectId, departmentId, ct);
        link.Status = ProjectDepartmentStatus.Left;
        await db.SaveChangesAsync(ct);
        return await MapAsync(projectId, ct);
    }

    public async Task<ProjectDto> UpdateMetaAsync(Guid projectId, UpdateProjectMetaRequest request, Guid actorUserId, CancellationToken ct = default)
    {
        var actor = await RequireActor(actorUserId, ct);
        if (!AuthorizationGuard.Allows(actor, PermissionKeys.ManageProjects) && !actor.IsAdmin)
            throw new AppException("Метаданные проекта меняет только PM.", 403);

        var project = await LoadAsync(projectId, ct);
        if (!string.IsNullOrWhiteSpace(request.RagStatus))
        {
            if (!Enum.TryParse<RagStatus>(request.RagStatus, true, out var rag))
                throw new AppException("RAG: Green|Amber|Red.");
            project.RagStatus = rag;
        }
        if (request.IsWatched is bool watched)
            project.IsWatched = watched;

        if (request.ClearStartAt)
            project.StartAt = null;
        else if (request.StartAt.HasValue)
            project.StartAt = NormalizeDate(request.StartAt);

        if (request.ClearDueAt)
            project.DueAt = null;
        else if (request.DueAt.HasValue)
            project.DueAt = NormalizeDate(request.DueAt);

        ValidateDates(project.StartAt, project.DueAt);

        if (request.ClearExternalId)
            project.ExternalId = null;
        else if (request.ExternalId is not null)
            project.ExternalId = string.IsNullOrWhiteSpace(request.ExternalId) ? null : request.ExternalId.Trim();

        if (request.ClearErpMetadata)
            project.ErpMetadataJson = null;
        else if (request.ErpMetadataJson is not null)
            project.ErpMetadataJson = string.IsNullOrWhiteSpace(request.ErpMetadataJson)
                ? null
                : request.ErpMetadataJson.Trim();

        await db.SaveChangesAsync(ct);
        return await MapAsync(projectId, ct);
    }

    public async Task<ProjectErpLinkDto> GetErpLinkAsync(Guid projectId, Guid actorUserId, CancellationToken ct = default)
    {
        var actor = await RequireActor(actorUserId, ct);
        var project = await LoadAsync(projectId, ct);
        EnsureCanView(project, actor);

        object? metadata = null;
        if (!string.IsNullOrWhiteSpace(project.ErpMetadataJson))
        {
            try
            {
                metadata = System.Text.Json.JsonSerializer.Deserialize<System.Text.Json.JsonElement>(project.ErpMetadataJson);
            }
            catch
            {
                metadata = project.ErpMetadataJson;
            }
        }

        return new ProjectErpLinkDto(project.Id, project.ExternalId, metadata);
    }

    public async Task DeleteAsync(Guid projectId, Guid actorUserId, CancellationToken ct = default)
    {
        var actor = await RequireActor(actorUserId, ct);
        if (!AuthorizationGuard.Allows(actor, PermissionKeys.ManageProjects) && !actor.IsAdmin)
            throw new AppException("Удаляет проект только PM.", 403);

        var project = await LoadAsync(projectId, ct);
        project.IsActive = false;
        await db.SaveChangesAsync(ct);
    }

    public async Task<ProjectFileDto> UploadFileAsync(
        Guid projectId,
        Stream content,
        string fileName,
        string? contentType,
        Guid actorUserId,
        CancellationToken ct = default)
    {
        var actor = await RequireActor(actorUserId, ct);
        if (!AuthorizationGuard.Allows(actor, PermissionKeys.ManageProjects) && !actor.IsAdmin)
            throw new AppException("Файлы проекта загружает только PM.", 403);

        _ = await LoadAsync(projectId, ct);
        var stored = await storage.SaveAsync(content, fileName, contentType, ct);
        var file = new ProjectFile
        {
            ProjectId = projectId,
            StorageKey = stored.StorageKey,
            FileName = stored.FileName,
            ContentType = stored.ContentType,
            SizeBytes = stored.SizeBytes,
            UploadedByUserId = actorUserId,
            UploadedAt = DateTime.UtcNow
        };
        db.ProjectFiles.Add(file);
        await db.SaveChangesAsync(ct);
        return MapFile(file);
    }

    public async Task<(Stream Stream, string FileName, string? ContentType)> DownloadFileAsync(
        Guid projectId,
        Guid fileId,
        Guid actorUserId,
        CancellationToken ct = default)
    {
        var actor = await RequireActor(actorUserId, ct);
        var project = await LoadAsync(projectId, ct);
        EnsureCanView(project, actor);

        var file = await db.ProjectFiles.AsNoTracking()
            .FirstOrDefaultAsync(f => f.Id == fileId && f.ProjectId == projectId, ct)
            ?? throw new AppException("Файл не найден.", 404);

        var opened = await storage.OpenAsync(file.StorageKey, ArtifactLocation.Active, ct)
                     ?? throw new AppException("Файл не найден на диске.", 404);
        return (opened.Stream, file.FileName, file.ContentType);
    }

    public async Task DeleteFileAsync(Guid projectId, Guid fileId, Guid actorUserId, CancellationToken ct = default)
    {
        var actor = await RequireActor(actorUserId, ct);
        if (!AuthorizationGuard.Allows(actor, PermissionKeys.ManageProjects) && !actor.IsAdmin)
            throw new AppException("Файлы проекта удаляет только PM.", 403);

        _ = await LoadAsync(projectId, ct);
        var file = await db.ProjectFiles.FirstOrDefaultAsync(f => f.Id == fileId && f.ProjectId == projectId, ct)
                   ?? throw new AppException("Файл не найден.", 404);
        db.ProjectFiles.Remove(file);
        await db.SaveChangesAsync(ct);
    }

    public async Task<ProjectPlanDto> GetPlanAsync(Guid projectId, Guid actorUserId, CancellationToken ct = default)
    {
        var actor = await RequireActor(actorUserId, ct);
        var project = await LoadAsync(projectId, ct);
        EnsureCanView(project, actor);

        if (!(AuthorizationGuard.Allows(actor, PermissionKeys.ManageProjects)
              || actor.HasGlobalRole(SystemRole.Director)
              || AuthorizationGuard.Allows(actor, PermissionKeys.ViewOrgReports)
              || actor.IsAdmin))
            throw new AppException("План проекта доступен PM, директору и администратору.", 403);

        var tasks = await db.Tasks.AsNoTracking()
            .Include(t => t.Assignee)
            .Where(t => t.ProjectId == projectId)
            .OrderBy(t => t.CreatedAt)
            .ToListAsync(ct);

        var byParent = tasks.ToLookup(t => t.ParentTaskId);
        var roots = tasks.Where(t => t.ParentTaskId is null).OrderBy(t => t.CreatedAt).ToList();
        var ordered = new List<(WorkTask task, string wbs, int depth)>();

        void Walk(WorkTask task, string wbs, int depth)
        {
            ordered.Add((task, wbs, depth));
            var i = 1;
            foreach (var child in byParent[task.Id].OrderBy(c => c.CreatedAt))
            {
                Walk(child, $"{wbs}.{i}", depth + 1);
                i++;
            }
        }

        var rootIdx = 1;
        foreach (var root in roots)
        {
            Walk(root, rootIdx.ToString(), 0);
            rootIdx++;
        }

        // Orphans with missing parent still show
        var seen = ordered.Select(x => x.task.Id).ToHashSet();
        foreach (var orphan in tasks.Where(t => !seen.Contains(t.Id)).OrderBy(t => t.CreatedAt))
        {
            ordered.Add((orphan, (ordered.Count + 1).ToString(), 0));
        }

        var planTasks = ordered.Select(x =>
        {
            var start = (x.task.PlannedStart ?? x.task.CreatedAt).Date;
            var end = (x.task.PlannedEnd ?? x.task.CompletedAt ?? x.task.DueAt ?? x.task.CreatedAt.AddDays(3)).Date;
            if (end < start) end = start;
            var days = Math.Max(1, (int)(end - start).TotalDays + 1);
            return new ProjectPlanTaskDto(
                x.task.Id,
                x.task.ParentTaskId,
                x.wbs,
                x.task.Title,
                x.task.Status.ToString(),
                x.task.Priority.ToString(),
                start,
                end,
                days,
                x.task.Assignee?.Login,
                x.task.Assignee?.DisplayName,
                x.depth,
                x.task.PlannedStart?.Date,
                x.task.PlannedEnd?.Date);
        }).ToList();

        var deps = await db.TaskDependencies.AsNoTracking()
            .Where(d => d.ProjectId == projectId)
            .Select(d => new ProjectPlanDependencyDto(
                d.Id, d.PredecessorTaskId, d.SuccessorTaskId, d.Type.ToString(), d.LagDays))
            .ToListAsync(ct);

        DateTime? rangeStart = planTasks.Count == 0 ? null : planTasks.Min(t => t.Start);
        DateTime? rangeEnd = planTasks.Count == 0 ? null : planTasks.Max(t => t.End);

        return new ProjectPlanDto(project.Id, project.Title, rangeStart, rangeEnd, planTasks, deps);
    }

    public async Task<ProjectPlanDependencyDto> AddDependencyAsync(
        Guid projectId, CreateTaskDependencyRequest request, Guid actorUserId, CancellationToken ct = default)
    {
        EnsureCanManagePlan(await RequireActor(actorUserId, ct));
        _ = await LoadAsync(projectId, ct);

        if (request.PredecessorTaskId == request.SuccessorTaskId)
            throw new AppException("Задача не может зависеть от самой себя.");

        if (!Enum.TryParse<TaskDependencyType>(request.Type, true, out var depType))
            throw new AppException("Неверный тип зависимости (FinishToStart / StartToStart).");

        var taskIds = await db.Tasks.AsNoTracking()
            .Where(t => t.ProjectId == projectId)
            .Select(t => t.Id)
            .ToListAsync(ct);
        var idSet = taskIds.ToHashSet();
        if (!idSet.Contains(request.PredecessorTaskId) || !idSet.Contains(request.SuccessorTaskId))
            throw new AppException("Обе задачи должны принадлежать проекту.");

        await EnsureNoDependencyCycleAsync(projectId, request.PredecessorTaskId, request.SuccessorTaskId, ct);

        var dep = new TaskDependency
        {
            ProjectId = projectId,
            PredecessorTaskId = request.PredecessorTaskId,
            SuccessorTaskId = request.SuccessorTaskId,
            Type = depType,
            LagDays = request.LagDays
        };
        db.TaskDependencies.Add(dep);
        await db.SaveChangesAsync(ct);
        await RecalculateSuccessorScheduleAsync(dep, ct);
        return new ProjectPlanDependencyDto(dep.Id, dep.PredecessorTaskId, dep.SuccessorTaskId, dep.Type.ToString(), dep.LagDays);
    }

    public async Task DeleteDependencyAsync(Guid projectId, Guid dependencyId, Guid actorUserId, CancellationToken ct = default)
    {
        EnsureCanManagePlan(await RequireActor(actorUserId, ct));
        var dep = await db.TaskDependencies.FirstOrDefaultAsync(d => d.Id == dependencyId && d.ProjectId == projectId, ct)
                  ?? throw new AppException("Зависимость не найдена.", 404);
        db.TaskDependencies.Remove(dep);
        await db.SaveChangesAsync(ct);
    }

    private static void EnsureCanManagePlan(VisibilityActor actor)
    {
        if (!AuthorizationGuard.Allows(actor, PermissionKeys.ManageProjects) && !actor.IsAdmin)
            throw new AppException("Зависимости плана управляет PM.", 403);
    }

    private async Task EnsureNoDependencyCycleAsync(
        Guid projectId, Guid predecessorId, Guid successorId, CancellationToken ct)
    {
        var edges = await db.TaskDependencies.AsNoTracking()
            .Where(d => d.ProjectId == projectId)
            .Select(d => new { d.PredecessorTaskId, d.SuccessorTaskId })
            .ToListAsync(ct);

        var adj = new Dictionary<Guid, List<Guid>>();
        foreach (var e in edges)
        {
            if (!adj.TryGetValue(e.PredecessorTaskId, out var list))
            {
                list = [];
                adj[e.PredecessorTaskId] = list;
            }
            list.Add(e.SuccessorTaskId);
        }

        if (!adj.TryGetValue(successorId, out var fromSucc))
            return;

        var stack = new Stack<Guid>();
        var seen = new HashSet<Guid>();
        stack.Push(successorId);
        while (stack.Count > 0)
        {
            var cur = stack.Pop();
            if (!seen.Add(cur)) continue;
            if (cur == predecessorId)
                throw new AppException("Зависимость создаёт цикл в плане.", 409);
            if (!adj.TryGetValue(cur, out var next)) continue;
            foreach (var n in next) stack.Push(n);
        }
    }

    private async Task RecalculateSuccessorScheduleAsync(TaskDependency dep, CancellationToken ct)
    {
        var pred = await db.Tasks.FirstAsync(t => t.Id == dep.PredecessorTaskId, ct);
        var succ = await db.Tasks.FirstAsync(t => t.Id == dep.SuccessorTaskId, ct);

        var predStart = (pred.PlannedStart ?? pred.CreatedAt).Date;
        var predEnd = (pred.PlannedEnd ?? pred.CompletedAt ?? pred.DueAt ?? pred.CreatedAt.AddDays(3)).Date;
        var anchor = dep.Type == TaskDependencyType.StartToStart ? predStart : predEnd;
        var newStart = anchor.AddDays(dep.LagDays);
        var duration = succ.PlannedEnd is DateTime pe && succ.PlannedStart is DateTime ps
            ? Math.Max(1, (int)(pe.Date - ps.Date).TotalDays + 1)
            : Math.Max(1, (int)((succ.DueAt ?? succ.CreatedAt.AddDays(3)).Date - succ.CreatedAt.Date).TotalDays + 1);
        succ.PlannedStart = newStart;
        succ.PlannedEnd = newStart.AddDays(duration - 1);
        await db.SaveChangesAsync(ct);
    }

    private async Task<VisibilityActor> RequireActor(Guid userId, CancellationToken ct) =>
        await auth.GetActorAsync(userId, ct) ?? throw new AppException("Пользователь не найден.", 401);

    private static void EnsureHead(VisibilityActor actor, Guid departmentId)
    {
        if (!actor.IsHeadOf(departmentId)
            && !AuthorizationGuard.Allows(actor, PermissionKeys.ManageProjects, departmentId)
            && !actor.IsAdmin)
            throw new AppException("Нужен Head отдела.", 403);
    }

    private void EnsureCanView(Project project, VisibilityActor actor)
    {
        var visibleDepts = project.Departments
            .Where(d => d.Status is ProjectDepartmentStatus.Active or ProjectDepartmentStatus.Invited)
            .Select(d => d.DepartmentId).ToList();
        if (!visibility.CanViewProject(project.Id, visibleDepts, actor)
            && !actor.HasGlobalRole(SystemRole.Director)
            && !AuthorizationGuard.Allows(actor, PermissionKeys.ViewOrgReports)
            && !actor.IsAdmin
            && !AuthorizationGuard.Allows(actor, PermissionKeys.ManageProjects)
            && !AuthorizationGuard.Allows(actor, PermissionKeys.ViewAllProjects))
            throw new AppException("Нет доступа к проекту.", 403);
    }

    private async Task<Project> LoadAsync(Guid projectId, CancellationToken ct) =>
        await db.Projects
            .Include(p => p.Departments).ThenInclude(d => d.Department)
            .Include(p => p.Files)
            .FirstOrDefaultAsync(p => p.Id == projectId && p.IsActive, ct)
        ?? throw new AppException("Проект не найден.", 404);

    private static void ValidateDates(DateTime? startAt, DateTime? dueAt)
    {
        if (startAt is DateTime s && dueAt is DateTime d && d.Date < s.Date)
            throw new AppException("Срок окончания не может быть раньше даты начала.");
    }

    private static DateTime? NormalizeDate(DateTime? value)
    {
        if (value is null) return null;
        var v = value.Value;
        if (v.Kind == DateTimeKind.Unspecified)
            return DateTime.SpecifyKind(v.Date, DateTimeKind.Utc);
        return v.ToUniversalTime().Date;
    }

    private static ProjectFileDto MapFile(ProjectFile f) =>
        new(f.Id, f.FileName, f.SizeBytes, f.ContentType, f.UploadedAt);

    private async Task<ProjectDepartment> GetLinkAsync(Guid projectId, Guid departmentId, CancellationToken ct) =>
        await db.ProjectDepartments.FirstOrDefaultAsync(pd => pd.ProjectId == projectId && pd.DepartmentId == departmentId, ct)
        ?? throw new AppException("Связь проект–отдел не найдена.", 404);

    private async Task NotifyProjectManagers(string title, string body, Guid? actorUserId, CancellationToken ct)
    {
        var pms = await db.UserRoleAssignments
            .Where(r => r.Role == SystemRole.ProjectManager && r.RevokedAt == null)
            .Select(r => r.UserId).Distinct().ToListAsync(ct);
        foreach (var id in pms)
            await notifier.NotifyAsync(id, title, body, null, actorUserId, "Project", ct);
    }

    private async Task<string?> ResolvePendingKindAsync(ProjectDepartment link, CancellationToken ct)
    {
        if (link.Status != ProjectDepartmentStatus.Invited)
            return null;
        if (link.RequestedByUserId is null)
            return "Invite";

        var isHeadRequester = await db.UserRoleAssignments.AnyAsync(r =>
            r.UserId == link.RequestedByUserId
            && r.Role == SystemRole.DepartmentHead
            && r.ScopeDepartmentId == link.DepartmentId
            && r.RevokedAt == null, ct);
        return isHeadRequester ? "JoinRequest" : "Invite";
    }

    private async Task NotifyHeads(Guid departmentId, string title, string body, Guid? taskId, Guid? actorUserId, CancellationToken ct)
    {
        var heads = await db.UserRoleAssignments
            .Where(r => r.Role == SystemRole.DepartmentHead && r.ScopeDepartmentId == departmentId && r.RevokedAt == null)
            .Select(r => r.UserId).Distinct().ToListAsync(ct);
        foreach (var id in heads)
            await notifier.NotifyAsync(id, title, body, taskId, actorUserId, "Project", ct);
    }

    private async Task<ProjectDto> MapAsync(Guid projectId, CancellationToken ct)
    {
        var p = await LoadAsync(projectId, ct);
        var depts = new List<ProjectDepartmentDto>();
        foreach (var d in p.Departments)
        {
            depts.Add(new ProjectDepartmentDto(
                d.DepartmentId,
                d.Department.Code,
                d.Status.ToString(),
                d.JoinedAt,
                d.RequestedByUserId,
                await ResolvePendingKindAsync(d, ct)));
        }

        return new ProjectDto(
            p.Id,
            p.Title,
            p.Description,
            p.RagStatus.ToString(),
            p.IsWatched,
            p.CreatedByUserId,
            p.CreatedAt,
            p.StartAt,
            p.DueAt,
            depts,
            p.Files.OrderByDescending(f => f.UploadedAt).Select(MapFile).ToList());
    }
}
