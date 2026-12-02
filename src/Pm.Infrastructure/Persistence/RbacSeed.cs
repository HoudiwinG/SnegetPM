using Microsoft.EntityFrameworkCore;
using Pm.Domain.Auth;
using Pm.Domain.Entities;
using Pm.Domain.Enums;

namespace Pm.Infrastructure.Persistence;

public static class RbacSeed
{
    public static readonly Guid RoleAdmin = Guid.Parse("55555555-5555-5555-5555-555555555501");
    public static readonly Guid RoleDirector = Guid.Parse("55555555-5555-5555-5555-555555555502");
    public static readonly Guid RolePm = Guid.Parse("55555555-5555-5555-5555-555555555503");
    public static readonly Guid RoleHead = Guid.Parse("55555555-5555-5555-5555-555555555504");
    public static readonly Guid RoleSpecialist = Guid.Parse("55555555-5555-5555-5555-555555555506");

    public static async Task EnsureAsync(AppDbContext db, CancellationToken ct = default)
    {
        await EnsurePermissionsAsync(db, ct);
        await EnsureSystemRolesAsync(db, ct);
        await SyncSystemRolePermissionsAsync(db, ct);
    }

    private static async Task EnsurePermissionsAsync(AppDbContext db, CancellationToken ct)
    {
        var existing = await db.Permissions.ToDictionaryAsync(p => p.Key, ct);
        foreach (var (key, group, name, description) in PermissionKeys.Catalog)
        {
            if (existing.TryGetValue(key, out var p))
            {
                p.Group = group;
                p.Name = name;
                p.Description = description;
            }
            else
            {
                db.Permissions.Add(new PermissionDefinition
                {
                    Key = key,
                    Group = group,
                    Name = name,
                    Description = description
                });
            }
        }
        await db.SaveChangesAsync(ct);
    }

    private static async Task EnsureSystemRolesAsync(AppDbContext db, CancellationToken ct)
    {
        async Task Upsert(Guid id, string code, string name, string description, bool requiresScope, SystemRole builtIn)
        {
            var role = await db.AccessRoles.FirstOrDefaultAsync(r => r.Id == id || r.Code == code, ct);
            if (role is null)
            {
                db.AccessRoles.Add(new AccessRole
                {
                    Id = id,
                    Code = code,
                    Name = name,
                    Description = description,
                    IsSystem = true,
                    IsActive = true,
                    RequiresDepartmentScope = requiresScope,
                    BuiltInSystemRole = builtIn
                });
            }
            else
            {
                role.Code = code;
                role.Name = name;
                role.Description = description;
                role.IsSystem = true;
                role.RequiresDepartmentScope = requiresScope;
                role.BuiltInSystemRole = builtIn;
                if (role.Id != id && !await db.AccessRoles.AnyAsync(r => r.Id == id, ct))
                {
                    // keep existing id if already referenced
                }
            }
        }

        await Upsert(RoleAdmin, "ADMIN", "Администратор", "Полный доступ", false, SystemRole.Admin);
        await Upsert(RoleDirector, "DIRECTOR", "Директор", "Орг. отчёты", false, SystemRole.Director);
        await Upsert(RolePm, "PROJECT_MANAGER", "Руководитель проектов", "Проекты и отчёты", false, SystemRole.ProjectManager);
        await Upsert(RoleHead, "DEPARTMENT_HEAD", "Начальник отдела", "Управление отделом (scope)", true, SystemRole.DepartmentHead);
        await Upsert(RoleSpecialist, "SPECIALIST", "Специалист", "Работа в отделе (scope)", true, SystemRole.Specialist);
        await db.SaveChangesAsync(ct);
    }

    private static async Task SyncSystemRolePermissionsAsync(AppDbContext db, CancellationToken ct)
    {
        var perms = await db.Permissions.ToDictionaryAsync(p => p.Key, p => p.Id, ct);
        var roles = await db.AccessRoles.Include(r => r.Permissions).ToListAsync(ct);

        void SetPermissions(AccessRole role, params string[] keys)
        {
            var want = keys.Where(perms.ContainsKey).Select(k => perms[k]).ToHashSet();
            var have = role.Permissions.Select(p => p.PermissionId).ToHashSet();
            foreach (var remove in role.Permissions.Where(p => !want.Contains(p.PermissionId)).ToList())
                db.AccessRolePermissions.Remove(remove);
            foreach (var add in want.Where(id => !have.Contains(id)))
            {
                db.AccessRolePermissions.Add(new AccessRolePermission
                {
                    AccessRoleId = role.Id,
                    PermissionId = add
                });
            }
        }

        // Only seed defaults once for system roles that have zero permissions.
        // If admin already customized permissions (count > 0), leave them.
        foreach (var role in roles.Where(r => r.IsSystem))
        {
            if (role.Permissions.Count > 0)
                continue;

            switch (role.BuiltInSystemRole)
            {
                case SystemRole.Admin:
                    SetPermissions(role, PermissionKeys.Catalog.Select(c => c.Key).ToArray());
                    break;
                case SystemRole.Director:
                    SetPermissions(role,
                        PermissionKeys.ViewOrgReports,
                        PermissionKeys.ViewDepartmentReports,
                        PermissionKeys.ViewAllProjects);
                    break;
                case SystemRole.ProjectManager:
                    SetPermissions(role,
                        PermissionKeys.ManageProjects,
                        PermissionKeys.ViewAllProjects,
                        PermissionKeys.ViewDepartmentReports,
                        PermissionKeys.ViewOrgReports,
                        PermissionKeys.MutateTasks);
                    break;
                case SystemRole.DepartmentHead:
                    SetPermissions(role,
                        PermissionKeys.OpenDepartmentBoard,
                        PermissionKeys.ViewDepartmentBoardFull,
                        PermissionKeys.CreateOperationalTasks,
                        PermissionKeys.AssignTasks,
                        PermissionKeys.ApproveTransfers,
                        PermissionKeys.MutateTasks,
                        PermissionKeys.JoinProjects,
                        PermissionKeys.ViewDepartmentReports);
                    break;
                case SystemRole.Specialist:
                    SetPermissions(role,
                        PermissionKeys.OpenDepartmentBoard,
                        PermissionKeys.ViewSpecialistBoard,
                        PermissionKeys.ClaimFromBacklog,
                        PermissionKeys.MutateTasks,
                        PermissionKeys.JoinProjects);
                    break;
            }
        }

        await db.SaveChangesAsync(ct);
    }
}
