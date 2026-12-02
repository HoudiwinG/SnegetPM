namespace Pm.Domain.Entities;

using Pm.Domain.Common;

public class ProjectTemplate : Entity
{
    public string Code { get; set; } = string.Empty;
    public string Name { get; set; } = string.Empty;
    public string? Description { get; set; }
    public bool IsActive { get; set; } = true;

    public ICollection<ProjectTemplateNode> Nodes { get; set; } = new List<ProjectTemplateNode>();
}
