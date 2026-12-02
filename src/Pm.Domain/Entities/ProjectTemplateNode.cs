namespace Pm.Domain.Entities;

using Pm.Domain.Common;

public class ProjectTemplateNode : Entity
{
    public Guid TemplateId { get; set; }
    public Guid? ParentNodeId { get; set; }
    public string Title { get; set; } = string.Empty;
    public string Purpose { get; set; } = string.Empty;
    public string DoneCriteria { get; set; } = string.Empty;
    public int SortOrder { get; set; }
    public string? DefaultDepartmentCode { get; set; }

    public ProjectTemplate Template { get; set; } = null!;
    public ProjectTemplateNode? ParentNode { get; set; }
    public ICollection<ProjectTemplateNode> Children { get; set; } = new List<ProjectTemplateNode>();
}
