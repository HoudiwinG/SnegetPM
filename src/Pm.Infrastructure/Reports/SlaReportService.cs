using Microsoft.EntityFrameworkCore;
using Pm.Application.Auth;
using Pm.Application.Common;
using Pm.Application.Reports;
using Pm.Domain.Auth;
using Pm.Domain.Enums;
using Pm.Infrastructure.Auth;
using Pm.Infrastructure.Persistence;

namespace Pm.Infrastructure.Reports;

public sealed class SlaReportService(AppDbContext db, IAuthService auth) : ISlaReportService
{
    public async Task<SlaDashboardDto> GetDepartmentSlaAsync(Guid departmentId, Guid actorUserId, CancellationToken ct = default)
    {
        var actor = await auth.GetActorAsync(actorUserId, ct) ?? throw new AppException("Unauthorized", 401);
        if (!actor.IsHeadOf(departmentId)
            && !actor.HasGlobalRole(SystemRole.Director)
            && !AuthorizationGuard.Allows(actor, PermissionKeys.ViewOrgReports)
            && !actor.IsAdmin
            && !AuthorizationGuard.Allows(actor, PermissionKeys.ViewDepartmentReports, departmentId)
            && !AuthorizationGuard.Allows(actor, PermissionKeys.ManageProjects))
            throw new AppException("Нет доступа к SLA отдела.", 403);

        var dept = await db.Departments.AsNoTracking().FirstOrDefaultAsync(d => d.Id == departmentId, ct)
                   ?? throw new AppException("Отдел не найден.", 404);

        var tasks = await db.Tasks.AsNoTracking().Where(t => t.DepartmentId == departmentId).ToListAsync(ct);
        return Build(departmentId, dept.Code, tasks);
    }

    public async Task<SlaDashboardDto> GetOrgSlaAsync(Guid actorUserId, CancellationToken ct = default)
    {
        var actor = await auth.GetActorAsync(actorUserId, ct) ?? throw new AppException("Unauthorized", 401);
        if (!actor.HasGlobalRole(SystemRole.Director)
            && !AuthorizationGuard.Allows(actor, PermissionKeys.ViewOrgReports)
            && !actor.IsAdmin)
            throw new AppException("Организационный SLA — только Director/Admin.", 403);

        var tasks = await db.Tasks.AsNoTracking().ToListAsync(ct);
        return Build(null, null, tasks);
    }

    private static SlaDashboardDto Build(Guid? departmentId, string? code, List<Domain.Entities.WorkTask> tasks)
    {
        var now = DateTime.UtcNow;
        var closed = tasks.Where(t => t.Status == WorkTaskStatus.Done).ToList();
        var onTime = closed.Count(t => t.DueAt is null || (t.CompletedAt is DateTime c && c <= t.DueAt));
        var overdueOpen = tasks.Count(t =>
            t.DueAt is not null
            && t.DueAt < now
            && t.Status is not WorkTaskStatus.Done and not WorkTaskStatus.Rejected);
        var overtime = closed.Count(t => t.CompletedOvertime);

        var buckets = Enum.GetValues<TaskPriority>()
            .Select(p =>
            {
                var subset = closed.Where(t => t.Priority == p).ToList();
                var subsetOnTime = subset.Count(t => t.DueAt is null || (t.CompletedAt is DateTime c && c <= t.DueAt));
                var openOverdue = tasks.Count(t =>
                    t.Priority == p
                    && t.DueAt is not null
                    && t.DueAt < now
                    && t.Status is not WorkTaskStatus.Done and not WorkTaskStatus.Rejected);
                return new SlaPriorityBucketDto(
                    p.ToString(),
                    subset.Count,
                    subsetOnTime,
                    subset.Count == 0 ? 0 : Math.Round(100.0 * subsetOnTime / subset.Count, 1),
                    openOverdue,
                    subset.Count(t => t.CompletedOvertime));
            })
            .ToList();

        return new SlaDashboardDto(
            departmentId,
            code,
            closed.Count,
            onTime,
            closed.Count == 0 ? 0 : Math.Round(100.0 * onTime / closed.Count, 1),
            overdueOpen,
            overtime,
            buckets);
    }
}
