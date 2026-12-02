using FluentAssertions;
using Pm.Application.Tasks;
using Pm.Domain.Enums;

namespace Pm.Tests;

public class TaskWorkflowTests
{
    [Theory]
    [InlineData(WorkTaskStatus.Backlog, WorkTaskStatus.Doing, true)]
    [InlineData(WorkTaskStatus.Doing, WorkTaskStatus.Done, true)]
    [InlineData(WorkTaskStatus.Doing, WorkTaskStatus.Review, true)]
    [InlineData(WorkTaskStatus.Done, WorkTaskStatus.Doing, false)]
    [InlineData(WorkTaskStatus.Backlog, WorkTaskStatus.Done, false)]
    public void Transition_rules(WorkTaskStatus from, WorkTaskStatus to, bool expected)
    {
        TaskWorkflow.CanTransition(from, to).Should().Be(expected);
    }
}

public class WorkCalendarTests
{
    [Fact]
    public void Weekday_inside_window_is_not_overtime()
    {
        // Monday 10:00
        var local = new DateTime(2026, 8, 3, 10, 0, 0);
        WorkCalendar.IsCompletedOvertime(local).Should().BeFalse();
    }

    [Fact]
    public void After_1630_is_overtime()
    {
        var local = new DateTime(2026, 8, 3, 16, 32, 0);
        WorkCalendar.IsCompletedOvertime(local).Should().BeTrue();
    }

    [Fact]
    public void Weekend_is_overtime()
    {
        var local = new DateTime(2026, 8, 2, 12, 0, 0); // Sunday
        WorkCalendar.IsCompletedOvertime(local).Should().BeTrue();
    }

    [Fact]
    public void DueAt_by_priority()
    {
        var created = new DateTime(2026, 8, 4, 8, 0, 0, DateTimeKind.Utc);
        WorkCalendar.CalculateDueAt(created, TaskPriority.P1).Should().Be(created.AddHours(4));
        WorkCalendar.CalculateDueAt(created, TaskPriority.P4).Should().Be(created.AddDays(30));
    }

    [Fact]
    public void Max_subtask_depth_default_5()
    {
        WorkCalendar.GetMaxSubtaskDepth(new Dictionary<string, string>()).Should().Be(5);
        WorkCalendar.GetMaxSubtaskDepth(new Dictionary<string, string> { ["SubtaskMaxDepth"] = "3" }).Should().Be(3);
    }
}
