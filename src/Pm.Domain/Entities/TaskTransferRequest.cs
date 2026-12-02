namespace Pm.Domain.Entities;

using Pm.Domain.Common;
using Pm.Domain.Enums;

public class TaskTransferRequest : Entity
{
    public Guid TaskId { get; set; }
    public Guid InitiatorUserId { get; set; }
    public Guid FromDepartmentId { get; set; }
    public Guid ToDepartmentId { get; set; }
    public Guid? TargetAssigneeId { get; set; }

    public TransferRequestStatus Status { get; set; } = TransferRequestStatus.PendingSource;
    public string Reason { get; set; } = string.Empty;
    public string? SourceReviewComment { get; set; }
    public string? TargetReviewComment { get; set; }
    public Guid? SourceReviewedByUserId { get; set; }
    public Guid? TargetReviewedByUserId { get; set; }
    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;
    public DateTime? SourceReviewedAt { get; set; }
    public DateTime? TargetReviewedAt { get; set; }
    public DateTime? CompletedAt { get; set; }

    public WorkTask Task { get; set; } = null!;
    public User Initiator { get; set; } = null!;
    public Department FromDepartment { get; set; } = null!;
    public Department ToDepartment { get; set; } = null!;
    public User? TargetAssignee { get; set; }
}
