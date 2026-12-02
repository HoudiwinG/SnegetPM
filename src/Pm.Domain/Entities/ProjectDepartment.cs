namespace Pm.Domain.Entities;

using Pm.Domain.Enums;

public class ProjectDepartment
{
    public Guid ProjectId { get; set; }
    public Guid DepartmentId { get; set; }
    public ProjectDepartmentStatus Status { get; set; } = ProjectDepartmentStatus.Invited;
    public DateTime? JoinedAt { get; set; }
    public Guid? RequestedByUserId { get; set; }

    public Project Project { get; set; } = null!;
    public Department Department { get; set; } = null!;
    public User? RequestedBy { get; set; }
}
