using Microsoft.EntityFrameworkCore;
using Pm.Application.Auth;
using Pm.Application.Common;
using Pm.Application.Reports;
using Pm.Domain.Auth;
using Pm.Domain.Enums;
using Pm.Infrastructure.Auth;
using Pm.Infrastructure.Persistence;

namespace Pm.Infrastructure.Reports;

public sealed class ReportService(AppDbContext db, IAuthService auth) : IReportService
{
    public async Task<DepartmentReportDto> GetDepartmentAsync(Guid departmentId, Guid actorUserId, CancellationToken ct = default)
    {
        var actor = await auth.GetActorAsync(actorUserId, ct) ?? throw new AppException("Unauthorized", 401);
        if (!actor.IsHeadOf(departmentId)
            && !actor.HasGlobalRole(SystemRole.Director)
            && !AuthorizationGuard.Allows(actor, PermissionKeys.ViewOrgReports)
            && !actor.IsAdmin
            && !AuthorizationGuard.Allows(actor, PermissionKeys.ViewDepartmentReports, departmentId)
            && !AuthorizationGuard.Allows(actor, PermissionKeys.ManageProjects))
            throw new AppException("Нет доступа к отчёту отдела.", 403);

        var dept = await db.Departments.AsNoTracking().FirstOrDefaultAsync(d => d.Id == departmentId, ct)
                   ?? throw new AppException("Отдел не найден.", 404);

        var tasks = await db.Tasks.AsNoTracking().Where(t => t.DepartmentId == departmentId).ToListAsync(ct);
        var now = DateTime.UtcNow;
        var done = tasks.Count(t => t.Status == WorkTaskStatus.Done);
        return new DepartmentReportDto(
            dept.Id,
            dept.Code,
            tasks.Count,
            tasks.Count(t => t.Status == WorkTaskStatus.Backlog),
            tasks.Count(t => t.Status == WorkTaskStatus.Doing),
            done,
            tasks.Count(t => t.Status == WorkTaskStatus.Rejected),
            tasks.Count(t => t.DueAt is not null && t.DueAt < now && t.Status is not WorkTaskStatus.Done and not WorkTaskStatus.Rejected),
            tasks.Count(t => t.CompletedOvertime),
            tasks.Count == 0 ? 0 : Math.Round(100.0 * done / tasks.Count, 1));
    }

    public async Task<IReadOnlyList<ProjectsReportDto>> GetProjectsAsync(Guid actorUserId, CancellationToken ct = default)
    {
        var actor = await auth.GetActorAsync(actorUserId, ct) ?? throw new AppException("Unauthorized", 401);
        if (!AuthorizationGuard.Allows(actor, PermissionKeys.ManageProjects)
            && !actor.HasGlobalRole(SystemRole.Director)
            && !AuthorizationGuard.Allows(actor, PermissionKeys.ViewOrgReports)
            && !actor.IsAdmin)
            throw new AppException("Нет доступа к отчёту проектов.", 403);

        var projects = await db.Projects.AsNoTracking()
            .Include(p => p.Departments)
            .Include(p => p.Tasks)
            .Where(p => p.IsActive)
            .ToListAsync(ct);

        return projects.Select(p => new ProjectsReportDto(
            p.Id,
            p.Title,
            p.RagStatus.ToString(),
            p.Tasks.Count,
            p.Tasks.Count(t => t.Status == WorkTaskStatus.Done),
            p.Departments.Count(d => d.Status == ProjectDepartmentStatus.Active))).ToList();
    }

    public async Task<DirectorReportDto> GetDirectorAsync(Guid actorUserId, CancellationToken ct = default)
    {
        var actor = await auth.GetActorAsync(actorUserId, ct) ?? throw new AppException("Unauthorized", 401);
        if (!actor.HasGlobalRole(SystemRole.Director)
            && !AuthorizationGuard.Allows(actor, PermissionKeys.ViewOrgReports)
            && !actor.IsAdmin)
            throw new AppException("Отчёт Director только для руководства.", 403);

        var deptIds = await db.Departments.AsNoTracking().Where(d => d.IsActive).Select(d => d.Id).ToListAsync(ct);
        var departments = new List<DepartmentReportDto>();
        foreach (var id in deptIds)
            departments.Add(await GetDepartmentAsync(id, actorUserId, ct));

        var projects = await GetProjectsAsync(actorUserId, ct);
        return new DirectorReportDto(departments, projects);
    }

    public async Task<DirectorPulseDto> GetPulseAsync(Guid actorUserId, CancellationToken ct = default)
    {
        var actor = await auth.GetActorAsync(actorUserId, ct) ?? throw new AppException("Unauthorized", 401);
        if (!actor.HasGlobalRole(SystemRole.Director)
            && !AuthorizationGuard.Allows(actor, PermissionKeys.ViewOrgReports)
            && !actor.IsAdmin)
            throw new AppException("Pulse доступен только руководству.", 403);

        var now = DateTime.UtcNow;
        var staleBefore = now.AddDays(-3);

        var openTasks = await db.Tasks.AsNoTracking()
            .Include(t => t.Department)
            .Include(t => t.Assignee)
            .Where(t => t.Status != WorkTaskStatus.Done && t.Status != WorkTaskStatus.Rejected)
            .ToListAsync(ct);

        var overdueByPriority = openTasks
            .Where(t => t.DueAt is not null && t.DueAt < now)
            .GroupBy(t => t.Priority)
            .OrderBy(g => g.Key)
            .Select(g => new PulsePriorityCountDto(g.Key.ToString(), g.Count()))
            .ToList();

        var wipRaw = await db.SystemPolicies.AsNoTracking()
            .Where(p => p.Key == "SpecialistWipLimit")
            .Select(p => p.Value)
            .FirstOrDefaultAsync(ct);
        var wipLimit = int.TryParse(wipRaw, out var w) && w > 0 ? w : 25;

        var wipOverflow = openTasks
            .Where(t => t.AssigneeId is not null && t.Assignee is not null)
            .GroupBy(t => new { t.DepartmentId, DeptCode = t.Department.Code, UserId = t.AssigneeId!.Value, t.Assignee!.Login })
            .Where(g => g.Count() > wipLimit)
            .Select(g => new PulseWipOverflowDto(
                g.Key.DepartmentId,
                g.Key.DeptCode,
                g.Key.UserId,
                g.Key.Login,
                g.Count(),
                wipLimit))
            .OrderByDescending(x => x.OpenTasks)
            .ToList();

        var staleTransferTasks = openTasks
            .Where(t => t.Status == WorkTaskStatus.TransferPending)
            .ToList();

        var transferPending = await db.TaskTransferRequests.AsNoTracking()
            .Where(tr => tr.Status == TransferRequestStatus.PendingSource
                         || tr.Status == TransferRequestStatus.PendingTarget)
            .ToListAsync(ct);

        var transferByTask = transferPending
            .GroupBy(tr => tr.TaskId)
            .ToDictionary(g => g.Key, g => g.Min(x => x.CreatedAt));

        var staleTransfers = staleTransferTasks
            .Select(t =>
            {
                var since = transferByTask.TryGetValue(t.Id, out var created) ? created : t.CreatedAt;
                return new { Task = t, Since = since };
            })
            .Where(x => x.Since <= staleBefore)
            .Select(x => new PulseStaleTransferDto(
                x.Task.Id,
                x.Task.Title,
                x.Task.DepartmentId,
                x.Task.Department.Code,
                x.Since,
                (int)(now - x.Since).TotalDays))
            .OrderByDescending(x => x.AgeDays)
            .ToList();

        var depts = await db.Departments.AsNoTracking().Where(d => d.IsActive).ToListAsync(ct);
        var headDeptIds = await db.UserRoleAssignments.AsNoTracking()
            .Where(r => r.RevokedAt == null
                        && r.Role == SystemRole.DepartmentHead
                        && r.ScopeDepartmentId != null
                        && (r.ValidTo == null || r.ValidTo > now)
                        && r.ValidFrom <= now)
            .Select(r => r.ScopeDepartmentId!.Value)
            .Distinct()
            .ToListAsync(ct);
        var headSet = headDeptIds.ToHashSet();

        var withoutHead = depts
            .Where(d => !headSet.Contains(d.Id))
            .OrderBy(d => d.Code)
            .Select(d => new PulseDeptWithoutHeadDto(d.Id, d.Code, d.Name))
            .ToList();

        return new DirectorPulseDto(overdueByPriority, wipOverflow, staleTransfers, withoutHead);
    }
}
