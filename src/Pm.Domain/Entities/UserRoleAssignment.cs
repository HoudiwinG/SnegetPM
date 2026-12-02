namespace Pm.Domain.Entities;

using Pm.Domain.Common;
using Pm.Domain.Enums;

public class UserRoleAssignment : Entity
{
    public Guid UserId { get; set; }
    public SystemRole Role { get; set; }

    /// <summary>
    /// Обязателен для Specialist / DepartmentHead; null для PM / Director / Admin.
    /// </summary>
    public Guid? ScopeDepartmentId { get; set; }

    public string Basis { get; set; } = string.Empty;
    public Guid? GrantedByUserId { get; set; }
    public DateTime GrantedAt { get; set; } = DateTime.UtcNow;
    public DateTime ValidFrom { get; set; } = DateTime.UtcNow;
    public DateTime? ValidTo { get; set; }
    public DateTime? RevokedAt { get; set; }

    public User User { get; set; } = null!;
    public Department? ScopeDepartment { get; set; }
    public User? GrantedBy { get; set; }

    public bool IsActiveAt(DateTime utcNow) =>
        RevokedAt is null
        && ValidFrom <= utcNow
        && (ValidTo is null || ValidTo >= utcNow);
}
