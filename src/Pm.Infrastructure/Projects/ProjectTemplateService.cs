using Microsoft.EntityFrameworkCore;
using Pm.Application.Auth;
using Pm.Application.Common;
using Pm.Application.Projects;
using Pm.Application.Tasks;
using Pm.Domain.Auth;
using Pm.Domain.Entities;
using Pm.Domain.Enums;
using Pm.Infrastructure.Auth;
using Pm.Infrastructure.Persistence;

namespace Pm.Infrastructure.Projects;

public sealed class ProjectTemplateService(
    AppDbContext db,
    IAuthService auth,
    IProjectService projects) : IProjectTemplateService
{
    public async Task<IReadOnlyList<ProjectTemplateDto>> ListTemplatesAsync(Guid actorUserId, CancellationToken ct = default)
    {
        _ = await auth.GetActorAsync(actorUserId, ct) ?? throw new AppException("Unauthorized", 401);

        var templates = await db.ProjectTemplates.AsNoTracking()
            .Include(t => t.Nodes)
            .Where(t => t.IsActive)
            .OrderBy(t => t.Code)
            .ToListAsync(ct);

        return templates.Select(MapTemplate).ToList();
    }

    public async Task<ProjectDto> CreateProjectFromTemplateAsync(
        Guid templateId,
        CreateProjectFromTemplateRequest request,
        Guid actorUserId,
        CancellationToken ct = default)
    {
        var actor = await auth.GetActorAsync(actorUserId, ct) ?? throw new AppException("Unauthorized", 401);
        if (!AuthorizationGuard.Allows(actor, PermissionKeys.ManageProjects) && !actor.IsAdmin)
            throw new AppException("Проект из шаблона создаёт только PM.", 403);

        var template = await db.ProjectTemplates
            .Include(t => t.Nodes)
            .FirstOrDefaultAsync(t => t.Id == templateId && t.IsActive, ct)
            ?? throw new AppException("Шаблон не найден.", 404);

        var title = string.IsNullOrWhiteSpace(request.Title) ? template.Name : request.Title.Trim();
        var description = request.Description ?? template.Description;

        var project = await projects.CreateAsync(
            new CreateProjectRequest(title, description, request.PortfolioId, request.StartAt, request.DueAt),
            actorUserId,
            ct);

        var nodes = template.Nodes.OrderBy(n => n.SortOrder).ThenBy(n => n.Title).ToList();
        if (nodes.Count == 0)
            return project;

        // Parents before children regardless of SortOrder gaps
        var orderedNodes = new List<ProjectTemplateNode>();
        var remaining = nodes.ToList();
        while (remaining.Count > 0)
        {
            var batch = remaining
                .Where(n => n.ParentNodeId is null || orderedNodes.Any(o => o.Id == n.ParentNodeId))
                .OrderBy(n => n.SortOrder)
                .ThenBy(n => n.Title)
                .ToList();
            if (batch.Count == 0)
            {
                orderedNodes.AddRange(remaining.OrderBy(n => n.SortOrder).ThenBy(n => n.Title));
                break;
            }
            orderedNodes.AddRange(batch);
            remaining = remaining.Except(batch).ToList();
        }
        nodes = orderedNodes;

        var deptCodes = nodes
            .Select(n => n.DefaultDepartmentCode)
            .Append(request.DefaultDepartmentCode)
            .Where(c => !string.IsNullOrWhiteSpace(c))
            .Select(c => c!.Trim().ToUpperInvariant())
            .Distinct()
            .ToList();

        var departments = await db.Departments
            .Where(d => d.IsActive && deptCodes.Contains(d.Code))
            .ToDictionaryAsync(d => d.Code, d => d, StringComparer.OrdinalIgnoreCase, ct);

        Guid? fallbackDeptId = null;
        if (!string.IsNullOrWhiteSpace(request.DefaultDepartmentCode)
            && departments.TryGetValue(request.DefaultDepartmentCode.Trim(), out var fallbackDept))
            fallbackDeptId = fallbackDept.Id;
        else if (departments.Count == 1)
            fallbackDeptId = departments.Values.First().Id;
        else
        {
            var anyDept = await db.Departments.AsNoTracking()
                .Where(d => d.IsActive)
                .OrderBy(d => d.Code)
                .FirstOrDefaultAsync(ct);
            fallbackDeptId = anyDept?.Id;
        }

        if (fallbackDeptId is null)
            throw new AppException("Нет активного отдела для задач шаблона.");

        var now = DateTime.UtcNow;
        foreach (var deptId in departments.Values.Select(d => d.Id).Append(fallbackDeptId.Value).Distinct())
        {
            var existing = await db.ProjectDepartments.FirstOrDefaultAsync(
                pd => pd.ProjectId == project.Id && pd.DepartmentId == deptId, ct);
            if (existing is null)
            {
                db.ProjectDepartments.Add(new ProjectDepartment
                {
                    ProjectId = project.Id,
                    DepartmentId = deptId,
                    Status = ProjectDepartmentStatus.Active,
                    JoinedAt = now,
                    RequestedByUserId = actorUserId
                });
            }
            else if (existing.Status != ProjectDepartmentStatus.Active)
            {
                existing.Status = ProjectDepartmentStatus.Active;
                existing.JoinedAt = now;
            }
        }

        await db.SaveChangesAsync(ct);

        var nodeToTask = new Dictionary<Guid, Guid>();
        foreach (var node in nodes)
        {
            Guid departmentId = fallbackDeptId.Value;
            if (!string.IsNullOrWhiteSpace(node.DefaultDepartmentCode)
                && departments.TryGetValue(node.DefaultDepartmentCode.Trim(), out var mappedDept))
                departmentId = mappedDept.Id;

            Guid? parentTaskId = null;
            if (node.ParentNodeId is Guid parentNodeId && nodeToTask.TryGetValue(parentNodeId, out var parentId))
                parentTaskId = parentId;

            var task = new WorkTask
            {
                Title = node.Title.Trim(),
                Purpose = string.IsNullOrWhiteSpace(node.Purpose) ? node.Title.Trim() : node.Purpose.Trim(),
                DoneCriteria = string.IsNullOrWhiteSpace(node.DoneCriteria) ? "Выполнено" : node.DoneCriteria.Trim(),
                DepartmentId = departmentId,
                ProjectId = project.Id,
                ParentTaskId = parentTaskId,
                CreatedByUserId = actorUserId,
                WorkType = WorkType.Project,
                Source = TaskSource.ProjectPlanning,
                Priority = TaskPriority.P3,
                Status = WorkTaskStatus.Backlog,
                CreatedAt = now,
                DueAt = WorkCalendar.CalculateDueAt(now, TaskPriority.P3)
            };
            db.Tasks.Add(task);
            db.WorkEvents.Add(new WorkEvent
            {
                TaskId = task.Id,
                ActorUserId = actorUserId,
                EventType = "Created",
                Summary = $"Создана из шаблона {template.Code}",
                OccurredAt = now
            });
            nodeToTask[node.Id] = task.Id;
        }

        await db.SaveChangesAsync(ct);
        return await projects.GetAsync(project.Id, actorUserId, ct);
    }

    private static ProjectTemplateDto MapTemplate(ProjectTemplate t) =>
        new(
            t.Id,
            t.Code,
            t.Name,
            t.Description,
            t.IsActive,
            t.Nodes
                .OrderBy(n => n.SortOrder)
                .ThenBy(n => n.Title)
                .Select(n => new ProjectTemplateNodeDto(
                    n.Id,
                    n.ParentNodeId,
                    n.Title,
                    n.Purpose,
                    n.DoneCriteria,
                    n.SortOrder,
                    n.DefaultDepartmentCode))
                .ToList());
}
