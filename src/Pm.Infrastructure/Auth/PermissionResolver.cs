using Microsoft.EntityFrameworkCore;
using Pm.Domain.Auth;
using Pm.Domain.Enums;
using Pm.Infrastructure.Persistence;

namespace Pm.Infrastructure.Auth;

public sealed record ResolvedPermissions(
    IReadOnlyList<string> Global,
    IReadOnlyDictionary<Guid, IReadOnlyList<string>> ByDepartment);

public interface IPermissionResolver
{
    Task<ResolvedPermissions> ResolveAsync(Guid userId, CancellationToken ct = default);
}

public sealed class PermissionResolver(AppDbContext db) : IPermissionResolver
{
    public async Task<ResolvedPermissions> ResolveAsync(Guid userId, CancellationToken ct = default)
    {
        var now = DateTime.UtcNow;
        var global = new HashSet<string>(StringComparer.Ordinal);
        var byDept = new Dictionary<Guid, HashSet<string>>();

        void AddGlobal(IEnumerable<string> keys)
        {
            foreach (var k in keys) global.Add(k);
        }

        void AddScoped(Guid deptId, IEnumerable<string> keys)
        {
            if (!byDept.TryGetValue(deptId, out var set))
            {
                set = new HashSet<string>(StringComparer.Ordinal);
                byDept[deptId] = set;
            }
            foreach (var k in keys) set.Add(k);
        }

        // Legacy SystemRole → AccessRole.BuiltInSystemRole permissions
        var systemAssignments = await db.UserRoleAssignments.AsNoTracking()
            .Where(r => r.UserId == userId && r.RevokedAt == null)
            .ToListAsync(ct);

        var builtInRoles = await db.AccessRoles.AsNoTracking()
            .Include(r => r.Permissions).ThenInclude(p => p.Permission)
            .Where(r => r.IsActive && r.BuiltInSystemRole != null)
            .ToListAsync(ct);

        foreach (var assign in systemAssignments.Where(a => a.IsActiveAt(now)))
        {
            var accessRole = builtInRoles.FirstOrDefault(r => r.BuiltInSystemRole == assign.Role);
            if (accessRole is null) continue;
            var keys = accessRole.Permissions.Select(p => p.Permission.Key).ToList();
            if (assign.ScopeDepartmentId is Guid deptId)
                AddScoped(deptId, keys);
            else
                AddGlobal(keys);
        }

        // Explicit AccessRole assignments
        var custom = await db.UserAccessRoles.AsNoTracking()
            .Include(a => a.AccessRole).ThenInclude(r => r.Permissions).ThenInclude(p => p.Permission)
            .Where(a => a.UserId == userId && a.RevokedAt == null)
            .ToListAsync(ct);

        foreach (var assign in custom.Where(a => a.IsActiveAt(now) && a.AccessRole.IsActive))
        {
            var keys = assign.AccessRole.Permissions.Select(p => p.Permission.Key).ToList();
            if (assign.AccessRole.RequiresDepartmentScope)
            {
                if (assign.ScopeDepartmentId is Guid deptId)
                    AddScoped(deptId, keys);
            }
            else
                AddGlobal(keys);
        }

        return new ResolvedPermissions(
            global.OrderBy(x => x).ToList(),
            byDept.ToDictionary(
                kv => kv.Key,
                kv => (IReadOnlyList<string>)kv.Value.OrderBy(x => x).ToList()));
    }
}
