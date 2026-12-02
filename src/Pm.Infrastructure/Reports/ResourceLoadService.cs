using Microsoft.EntityFrameworkCore;
using Pm.Application.Auth;
using Pm.Application.Common;
using Pm.Application.Reports;
using Pm.Application.Visibility;
using Pm.Domain.Enums;
using Pm.Infrastructure.Auth;
using Pm.Infrastructure.Persistence;

namespace Pm.Infrastructure.Reports;

public sealed class ResourceLoadService(
    AppDbContext db,
    IAuthService auth,
    IVisibilityPolicy visibility) : IResourceLoadService
{
    public async Task<ResourceLoadDto> GetDepartmentResourceLoadAsync(
        Guid departmentId,
        DateOnly from,
        DateOnly to,
        Guid actorUserId,
        CancellationToken ct = default)
    {
        var actor = await auth.GetActorAsync(actorUserId, ct) ?? throw new AppException("Unauthorized", 401);
        if (!visibility.CanOpenDepartment(departmentId, actor)
            && !actor.HasGlobalRole(SystemRole.Director)
            && !actor.IsAdmin)
            throw new AppException("Нет доступа к загрузке отдела.", 403);

        if (to < from)
            throw new AppException("Параметр to должен быть >= from.");

        if ((to.ToDateTime(TimeOnly.MinValue) - from.ToDateTime(TimeOnly.MinValue)).TotalDays > 93)
            throw new AppException("Диапазон resource-load не больше 93 дней.");

        var dept = await db.Departments.AsNoTracking().FirstOrDefaultAsync(d => d.Id == departmentId && d.IsActive, ct)
                   ?? throw new AppException("Отдел не найден.", 404);

        var openTasks = await db.Tasks.AsNoTracking()
            .Include(t => t.Assignee)
            .Where(t => t.DepartmentId == departmentId
                        && t.AssigneeId != null
                        && t.Status != WorkTaskStatus.Done
                        && t.Status != WorkTaskStatus.Rejected)
            .ToListAsync(ct);

        var days = new List<DateOnly>();
        for (var d = from; d <= to; d = d.AddDays(1))
            days.Add(d);

        var byAssignee = openTasks
            .Where(t => t.Assignee is not null)
            .GroupBy(t => t.AssigneeId!.Value)
            .OrderBy(g => g.First().Assignee!.Login)
            .Select(g =>
            {
                var user = g.First().Assignee!;
                var dayLoads = days.Select(day =>
                {
                    var count = g.Count(t =>
                    {
                        var created = DateOnly.FromDateTime(t.CreatedAt.ToUniversalTime());
                        if (created > day) return false;
                        if (t.DueAt is DateTime due)
                        {
                            var dueDay = DateOnly.FromDateTime(due.ToUniversalTime());
                            return day <= dueDay;
                        }
                        return true;
                    });
                    return new ResourceLoadDayDto(day, count);
                }).ToList();

                return new ResourceLoadAssigneeDto(user.Id, user.Login, user.DisplayName, dayLoads);
            })
            .ToList();

        return new ResourceLoadDto(dept.Id, dept.Code, from, to, byAssignee);
    }
}
