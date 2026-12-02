namespace Pm.Domain.Entities;

using Pm.Domain.Common;

public class Department : Entity
{
    public string Code { get; set; } = string.Empty;
    public string Name { get; set; } = string.Empty;
    public bool IsActive { get; set; } = true;

    public ICollection<UserDepartment> Members { get; set; } = new List<UserDepartment>();
    public ICollection<ProjectDepartment> Projects { get; set; } = new List<ProjectDepartment>();
}
