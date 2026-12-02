namespace Pm.Domain.Entities;

using Pm.Domain.Common;

public class Notification : Entity
{
    public Guid UserId { get; set; }
    public string Title { get; set; } = string.Empty;
    public string Body { get; set; } = string.Empty;
    public string? Link { get; set; }
    public bool IsRead { get; set; }
    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;
    public Guid? RelatedTaskId { get; set; }

    /// <summary>Кто инициировал уведомление (назначил / прокомментировал / …).</summary>
    public Guid? ActorUserId { get; set; }

    /// <summary>Денормализованное имя на момент события.</summary>
    public string? ActorDisplayName { get; set; }

    /// <summary>Comment | Assignment | Rejection | Transfer | Project | System</summary>
    public string? SourceKind { get; set; }

    public User User { get; set; } = null!;
    public User? Actor { get; set; }
    public WorkTask? RelatedTask { get; set; }
}
