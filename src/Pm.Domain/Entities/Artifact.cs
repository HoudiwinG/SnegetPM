namespace Pm.Domain.Entities;

using Pm.Domain.Common;
using Pm.Domain.Enums;

public class Artifact : Entity
{
    public Guid TaskId { get; set; }
    public ArtifactKind Kind { get; set; }
    public ArtifactStorageState StorageState { get; set; } = ArtifactStorageState.Active;

    public string? Url { get; set; }
    public string? StorageKey { get; set; }
    public string? FileName { get; set; }
    public string? ContentType { get; set; }
    public long? SizeBytes { get; set; }

    public Guid UploadedByUserId { get; set; }
    public DateTime UploadedAt { get; set; } = DateTime.UtcNow;
    public DateTime? ArchivedAt { get; set; }
    public DateTime? DeletedAt { get; set; }

    public WorkTask Task { get; set; } = null!;
    public User UploadedBy { get; set; } = null!;
}
