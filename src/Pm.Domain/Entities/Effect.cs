namespace Pm.Domain.Entities;

using Pm.Domain.Common;

public class Effect : Entity
{
    public Guid TaskId { get; set; }
    public string Summary { get; set; } = string.Empty;
    public DateTime RecordedAt { get; set; } = DateTime.UtcNow;
    public Guid RecordedByUserId { get; set; }

    public WorkTask Task { get; set; } = null!;
    public User RecordedBy { get; set; } = null!;
}
