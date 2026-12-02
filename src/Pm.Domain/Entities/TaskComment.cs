namespace Pm.Domain.Entities;

using Pm.Domain.Common;

public class TaskComment : Entity
{
    public Guid TaskId { get; set; }
    public Guid AuthorUserId { get; set; }
    public string Body { get; set; } = string.Empty;
    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;

    public WorkTask Task { get; set; } = null!;
    public User Author { get; set; } = null!;
}
