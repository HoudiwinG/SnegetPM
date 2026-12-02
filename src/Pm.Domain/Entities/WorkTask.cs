namespace Pm.Domain.Entities;

using Pm.Domain.Common;
using Pm.Domain.Enums;

/// <summary>Задача / заявка (таблица tasks).</summary>
public class WorkTask : Entity
{
    public string Title { get; set; } = string.Empty;
    public string Purpose { get; set; } = string.Empty;
    public string DoneCriteria { get; set; } = string.Empty;
    public WorkType WorkType { get; set; } = WorkType.Operational;
    public TaskPriority Priority { get; set; } = TaskPriority.P3;
    public WorkTaskStatus Status { get; set; } = WorkTaskStatus.Backlog;
    public TaskSource Source { get; set; } = TaskSource.HeadCreated;

    public Guid DepartmentId { get; set; }
    public Guid? ProjectId { get; set; }
    public Guid? ParentTaskId { get; set; }
    public Guid? AssigneeId { get; set; }
    public Guid? RequesterUserId { get; set; }
    public Guid CreatedByUserId { get; set; }

    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;
    public DateTime? DueAt { get; set; }
    public DateTime? PlannedStart { get; set; }
    public DateTime? PlannedEnd { get; set; }
    public DateTime? CompletedAt { get; set; }
    public bool CompletedOvertime { get; set; }
    public bool NeedsManagementDecision { get; set; }
    public string? ReviewComment { get; set; }
    public string? ExternalId { get; set; }

    public Department Department { get; set; } = null!;
    public Project? Project { get; set; }
    public WorkTask? ParentTask { get; set; }
    public ICollection<WorkTask> Subtasks { get; set; } = new List<WorkTask>();
    public User? Assignee { get; set; }
    public User? Requester { get; set; }
    public User CreatedBy { get; set; } = null!;

    public Effect? Effect { get; set; }
    public ICollection<Artifact> Artifacts { get; set; } = new List<Artifact>();
    public ICollection<TaskComment> Comments { get; set; } = new List<TaskComment>();
    public ICollection<WorkEvent> Events { get; set; } = new List<WorkEvent>();
    public ICollection<TaskTransferRequest> TransferRequests { get; set; } = new List<TaskTransferRequest>();
}
