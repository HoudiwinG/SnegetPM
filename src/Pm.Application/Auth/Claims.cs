using System.Security.Claims;
using Pm.Domain.Enums;

namespace Pm.Application.Auth;

public interface ICurrentUserAccessor
{
    Guid? UserId { get; }
    IReadOnlyList<Guid> DepartmentIds { get; }
    IReadOnlyList<RoleClaim> Roles { get; }
    bool IsAuthenticated { get; }
}

public sealed record RoleClaim(SystemRole Role, Guid? ScopeDepartmentId);

public static class PmClaimTypes
{
    public const string DepartmentIds = "dept_ids";
    public const string RoleScope = "role_scope"; // format: Role or Role:guid
}

public static class ClaimsPrincipalExtensions
{
    public static Guid? GetUserId(this ClaimsPrincipal? user)
    {
        var raw = user?.FindFirst(ClaimTypes.NameIdentifier)?.Value
                  ?? user?.FindFirst("sub")?.Value;
        return Guid.TryParse(raw, out var id) ? id : null;
    }

    public static IReadOnlyList<Guid> GetDepartmentIds(this ClaimsPrincipal? user)
    {
        var raw = user?.FindFirst(PmClaimTypes.DepartmentIds)?.Value;
        if (string.IsNullOrWhiteSpace(raw))
            return [];

        return raw.Split(',', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries)
            .Select(x => Guid.TryParse(x, out var id) ? id : (Guid?)null)
            .Where(x => x.HasValue)
            .Select(x => x!.Value)
            .ToList();
    }

    public static IReadOnlyList<RoleClaim> GetRoleClaims(this ClaimsPrincipal? user)
    {
        var values = user?.FindAll(PmClaimTypes.RoleScope).Select(c => c.Value)
                     ?? Enumerable.Empty<string>();

        var list = new List<RoleClaim>();
        foreach (var value in values)
        {
            var parts = value.Split(':', 2);
            if (!Enum.TryParse<SystemRole>(parts[0], ignoreCase: true, out var role))
                continue;

            Guid? scope = null;
            if (parts.Length == 2 && Guid.TryParse(parts[1], out var deptId))
                scope = deptId;

            list.Add(new RoleClaim(role, scope));
        }

        return list;
    }
}
