using Pm.Domain.Enums;

namespace Pm.Application.Tasks;

public static class TaskWorkflow
{
    private static readonly Dictionary<WorkTaskStatus, HashSet<WorkTaskStatus>> Allowed = new()
    {
        [WorkTaskStatus.Backlog] =
        [
            WorkTaskStatus.Doing,
            WorkTaskStatus.Blocked,
            WorkTaskStatus.Rejected,
            WorkTaskStatus.TransferPending
        ],
        [WorkTaskStatus.Doing] =
        [
            WorkTaskStatus.Blocked,
            WorkTaskStatus.Review,
            WorkTaskStatus.Done,
            WorkTaskStatus.TransferPending,
            WorkTaskStatus.Backlog
        ],
        [WorkTaskStatus.Blocked] =
        [
            WorkTaskStatus.Doing,
            WorkTaskStatus.Backlog,
            WorkTaskStatus.TransferPending
        ],
        [WorkTaskStatus.TransferPending] =
        [
            WorkTaskStatus.Doing,
            WorkTaskStatus.Backlog,
            WorkTaskStatus.Blocked
        ],
        [WorkTaskStatus.Review] =
        [
            WorkTaskStatus.Doing,
            WorkTaskStatus.Done
        ],
        [WorkTaskStatus.Done] = [],
        [WorkTaskStatus.Rejected] =
        [
            WorkTaskStatus.Backlog
        ]
    };

    public static bool CanTransition(WorkTaskStatus from, WorkTaskStatus to) =>
        from != to && Allowed.TryGetValue(from, out var set) && set.Contains(to);

    public static void EnsureCanTransition(WorkTaskStatus from, WorkTaskStatus to)
    {
        if (!CanTransition(from, to))
            throw new Common.AppException($"Переход {from} → {to} недопустим.");
    }
}
