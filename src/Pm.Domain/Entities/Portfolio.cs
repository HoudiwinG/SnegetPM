namespace Pm.Domain.Entities;

using Pm.Domain.Common;

public class Portfolio : Entity
{
    public string Title { get; set; } = string.Empty;
    public string? Description { get; set; }

    public ICollection<Project> Projects { get; set; } = new List<Project>();
}
