namespace Pm.Domain.Entities;

using Pm.Domain.Common;

public class WorkEvent : Entity
{
    public Guid TaskId { get; set; }
    public string EventType { get; set; } = string.Empty;
    public string Summary { get; set; } = string.Empty;
    public string? PayloadJson { get; set; }
    public Guid? ActorUserId { get; set; }
    public DateTime OccurredAt { get; set; } = DateTime.UtcNow;

    public WorkTask Task { get; set; } = null!;
    public User? Actor { get; set; }
}
