using Pm.Domain.Enums;

namespace Pm.Application.Tasks;

/// <summary>
/// Рабочее окно пн–пт 08:00–16:30 (локальное время завода).
/// Done вне окна → CompletedOvertime.
/// </summary>
public static class WorkCalendar
{
    public static readonly TimeOnly WorkStart = new(8, 0);
    public static readonly TimeOnly WorkEnd = new(16, 30);

    /// <param name="localNow">Локальное время завода (не UTC).</param>
    public static bool IsWithinWorkHours(DateTime localNow)
    {
        if (localNow.DayOfWeek is DayOfWeek.Saturday or DayOfWeek.Sunday)
            return false;

        var time = TimeOnly.FromDateTime(localNow);
        return time >= WorkStart && time <= WorkEnd;
    }

    public static bool IsCompletedOvertime(DateTime completedAtLocal) =>
        !IsWithinWorkHours(completedAtLocal);

    /// <summary>
    /// dueAt от createdAt по приоритету (упрощённо для Phase A).
    /// P1: 4ч, P2: 1 раб.день, P3: 3 раб.дня, P4: 30 календ.дней.
    /// </summary>
    public static DateTime CalculateDueAt(DateTime createdAtUtc, TaskPriority priority) =>
        priority switch
        {
            TaskPriority.P1 => createdAtUtc.AddHours(4),
            TaskPriority.P2 => createdAtUtc.AddDays(1),
            TaskPriority.P3 => createdAtUtc.AddDays(3),
            TaskPriority.P4 => createdAtUtc.AddDays(30),
            _ => createdAtUtc.AddDays(3)
        };

    public static int GetMaxSubtaskDepth(IReadOnlyDictionary<string, string> policies)
    {
        if (policies.TryGetValue("SubtaskMaxDepth", out var raw) && int.TryParse(raw, out var depth))
            return Math.Clamp(depth, 1, 20);
        return 5;
    }
}
