namespace Pm.Domain.Entities;

using Pm.Domain.Common;

/// <summary>Системный аудит действий (логин, admin, чувствительные операции).</summary>
public class AuditEvent : Entity
{
    public DateTime OccurredAt { get; set; } = DateTime.UtcNow;
    public Guid? ActorUserId { get; set; }
    public string ActorLogin { get; set; } = string.Empty;
    public string Action { get; set; } = string.Empty;
    public string Category { get; set; } = "System";
    public string Summary { get; set; } = string.Empty;
    public string? DetailsJson { get; set; }
    public string? IpAddress { get; set; }

    public User? Actor { get; set; }
}
