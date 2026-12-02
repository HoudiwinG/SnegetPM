namespace Pm.Domain.Entities;

using Pm.Domain.Common;

public class ProjectFile : Entity
{
    public Guid ProjectId { get; set; }
    public string StorageKey { get; set; } = string.Empty;
    public string FileName { get; set; } = string.Empty;
    public string? ContentType { get; set; }
    public long SizeBytes { get; set; }
    public Guid UploadedByUserId { get; set; }
    public DateTime UploadedAt { get; set; } = DateTime.UtcNow;

    public Project Project { get; set; } = null!;
    public User UploadedBy { get; set; } = null!;
}
