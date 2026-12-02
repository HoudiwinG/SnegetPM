namespace Pm.Domain.Entities;

using Pm.Domain.Common;
using Pm.Domain.Enums;

public class TaskDependency : Entity
{
    public Guid ProjectId { get; set; }
    public Guid PredecessorTaskId { get; set; }
    public Guid SuccessorTaskId { get; set; }
    public TaskDependencyType Type { get; set; } = TaskDependencyType.FinishToStart;
    public int LagDays { get; set; }

    public Project Project { get; set; } = null!;
    public WorkTask PredecessorTask { get; set; } = null!;
    public WorkTask SuccessorTask { get; set; } = null!;
}
