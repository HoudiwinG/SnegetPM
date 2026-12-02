namespace Pm.Domain.Entities;

public class UserDepartment
{
    public Guid UserId { get; set; }
    public Guid DepartmentId { get; set; }
    public bool IsPrimary { get; set; }
    public bool IsActive { get; set; } = true;

    public User User { get; set; } = null!;
    public Department Department { get; set; } = null!;
}
