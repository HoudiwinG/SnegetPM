namespace Pm.Domain.Entities;

using Pm.Domain.Common;

public class WebhookSubscription : Entity
{
    public string Url { get; set; } = string.Empty;
    public string? Secret { get; set; }
    public string EventsJson { get; set; } = "[]";
    public bool IsActive { get; set; } = true;
    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;
}
