namespace Pm.Domain.Entities;

using Pm.Domain.Common;
using Pm.Domain.Enums;

public class Project : Entity
{
    public string Title { get; set; } = string.Empty;
    public string? Description { get; set; }
    public Guid CreatedByUserId { get; set; }
    public Guid? PortfolioId { get; set; }
    public RagStatus RagStatus { get; set; } = RagStatus.Green;
    public bool IsWatched { get; set; }
    public DateTime? StartAt { get; set; }
    public DateTime? DueAt { get; set; }
    public string? ExternalId { get; set; }
    public string? ErpMetadataJson { get; set; }
    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;
    public bool IsActive { get; set; } = true;

    public User CreatedBy { get; set; } = null!;
    public Portfolio? Portfolio { get; set; }
    public ICollection<ProjectDepartment> Departments { get; set; } = new List<ProjectDepartment>();
    public ICollection<WorkTask> Tasks { get; set; } = new List<WorkTask>();
    public ICollection<ProjectFile> Files { get; set; } = new List<ProjectFile>();
}
