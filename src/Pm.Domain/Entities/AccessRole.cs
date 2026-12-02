using Pm.Domain.Common;
using Pm.Domain.Enums;

namespace Pm.Domain.Entities;

public class AccessRole : Entity
{
    public string Code { get; set; } = string.Empty;
    public string Name { get; set; } = string.Empty;
    public string? Description { get; set; }
    public bool IsSystem { get; set; }
    public bool IsActive { get; set; } = true;

    /// <summary>Если true — при назначении обязателен ScopeDepartmentId.</summary>
    public bool RequiresDepartmentScope { get; set; }

    /// <summary>Связь с legacy SystemRole (для сидов и обратной совместимости).</summary>
    public SystemRole? BuiltInSystemRole { get; set; }

    public ICollection<AccessRolePermission> Permissions { get; set; } = new List<AccessRolePermission>();
    public ICollection<UserAccessRole> UserAssignments { get; set; } = new List<UserAccessRole>();
}

public class PermissionDefinition : Entity
{
    public string Key { get; set; } = string.Empty;
    public string Group { get; set; } = string.Empty;
    public string Name { get; set; } = string.Empty;
    public string? Description { get; set; }

    public ICollection<AccessRolePermission> RolePermissions { get; set; } = new List<AccessRolePermission>();
}

public class AccessRolePermission
{
    public Guid AccessRoleId { get; set; }
    public Guid PermissionId { get; set; }

    public AccessRole AccessRole { get; set; } = null!;
    public PermissionDefinition Permission { get; set; } = null!;
}

public class UserAccessRole : Entity
{
    public Guid UserId { get; set; }
    public Guid AccessRoleId { get; set; }
    public Guid? ScopeDepartmentId { get; set; }
    public string Basis { get; set; } = string.Empty;
    public Guid? GrantedByUserId { get; set; }
    public DateTime GrantedAt { get; set; } = DateTime.UtcNow;
    public DateTime ValidFrom { get; set; } = DateTime.UtcNow;
    public DateTime? ValidTo { get; set; }
    public DateTime? RevokedAt { get; set; }

    public User User { get; set; } = null!;
    public AccessRole AccessRole { get; set; } = null!;
    public Department? ScopeDepartment { get; set; }
    public User? GrantedBy { get; set; }

    public bool IsActiveAt(DateTime utcNow) =>
        RevokedAt is null
        && ValidFrom <= utcNow
        && (ValidTo is null || ValidTo >= utcNow);
}
