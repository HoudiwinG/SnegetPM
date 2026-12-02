using Microsoft.EntityFrameworkCore;
using Pm.Application.Auth;
using Pm.Application.Common;
using Pm.Application.Search;
using Pm.Application.Visibility;
using Pm.Domain.Auth;
using Pm.Domain.Enums;
using Pm.Infrastructure.Auth;
using Pm.Infrastructure.Persistence;

namespace Pm.Infrastructure.Search;

public sealed class SearchService(
    AppDbContext db,
    IAuthService auth,
    IVisibilityPolicy visibility) : ISearchService
{
    public async Task<SearchResultDto> SearchAsync(string? query, int limit, Guid actorUserId, CancellationToken ct = default)
    {
        var actor = await auth.GetActorAsync(actorUserId, ct) ?? throw new AppException("Unauthorized", 401);
        var q = (query ?? string.Empty).Trim();
        if (q.Length < 2)
            return new SearchResultDto(q, Array.Empty<SearchHitDto>());

        limit = Math.Clamp(limit <= 0 ? 20 : limit, 1, 50);
        var pattern = q.ToLowerInvariant();
        var hits = new List<SearchHitDto>();

        var projects = await db.Projects.AsNoTracking()
            .Include(p => p.Departments)
            .Where(p => p.IsActive && p.Title.ToLower().Contains(pattern))
            .OrderBy(p => p.Title)
            .Take(limit)
            .ToListAsync(ct);

        foreach (var p in projects)
        {
            var activeDeptIds = p.Departments
                .Where(d => d.Status == ProjectDepartmentStatus.Active)
                .Select(d => d.DepartmentId)
                .ToList();
            if (!visibility.CanViewProject(p.Id, activeDeptIds, actor)
                && !AuthorizationGuard.Allows(actor, PermissionKeys.ViewAllProjects)
                && !AuthorizationGuard.Allows(actor, PermissionKeys.ManageProjects)
                && !actor.IsAdmin
                && !actor.HasGlobalRole(SystemRole.Director)
                && !AuthorizationGuard.Allows(actor, PermissionKeys.ViewOrgReports))
                continue;

            hits.Add(new SearchHitDto("project", p.Id, p.Title, p.Description, p.Id, null, p.RagStatus.ToString()));
            if (hits.Count >= limit) break;
        }

        if (hits.Count < limit)
        {
            var remaining = limit - hits.Count;
            var tasks = await db.Tasks.AsNoTracking()
                .Include(t => t.Department)
                .Where(t => t.Title.ToLower().Contains(pattern) || t.Purpose.ToLower().Contains(pattern))
                .OrderByDescending(t => t.CreatedAt)
                .Take(remaining * 3)
                .ToListAsync(ct);

            foreach (var t in tasks)
            {
                if (!visibility.CanViewTask(t, actor) && !visibility.CanViewTask(t, actor, VisibilityContext.MyDay))
                    continue;

                hits.Add(new SearchHitDto(
                    "task",
                    t.Id,
                    t.Title,
                    t.Purpose.Length > 160 ? t.Purpose[..160] : t.Purpose,
                    t.ProjectId,
                    t.DepartmentId,
                    t.Status.ToString()));

                if (hits.Count >= limit) break;
            }
        }

        return new SearchResultDto(q, hits);
    }
}
