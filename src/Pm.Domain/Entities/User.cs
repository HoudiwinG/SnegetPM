namespace Pm.Domain.Entities;

using Pm.Domain.Common;

public class User : Entity
{
    public string Login { get; set; } = string.Empty;
    public string DisplayName { get; set; } = string.Empty;
    public string Email { get; set; } = string.Empty;
    public string PasswordHash { get; set; } = string.Empty;
    public bool IsActive { get; set; } = true;
    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;

    public ICollection<UserDepartment> Departments { get; set; } = new List<UserDepartment>();
    public ICollection<UserRoleAssignment> RoleAssignments { get; set; } = new List<UserRoleAssignment>();
    public ICollection<UserAccessRole> AccessRoles { get; set; } = new List<UserAccessRole>();
    public ICollection<Notification> Notifications { get; set; } = new List<Notification>();
}
