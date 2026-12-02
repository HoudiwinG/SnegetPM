using FluentAssertions;
using Pm.Application.Visibility;
using Pm.Domain.Entities;
using Pm.Domain.Enums;

namespace Pm.Tests;

public class VisibilityPolicyTests
{
    private readonly VisibilityPolicy _policy = new();
    private static readonly Guid It = Guid.Parse("22222222-2222-2222-2222-222222222201");
    private static readonly Guid Kipia = Guid.Parse("22222222-2222-2222-2222-222222222202");
    private static readonly Guid SpecDual = Guid.Parse("11111111-1111-1111-1111-111111111106");
    private static readonly Guid SpecIt = Guid.Parse("11111111-1111-1111-1111-111111111107");
    private static readonly Guid Other = Guid.Parse("aaaaaaaa-aaaa-aaaa-aaaa-aaaaaaaaaaaa");

    private static VisibilityActor DualSpecialist() => new(
        SpecDual,
        [It, Kipia],
        [
            (SystemRole.Specialist, It),
            (SystemRole.Specialist, Kipia)
        ]);

    private static VisibilityActor HeadIt() => new(
        Guid.Parse("11111111-1111-1111-1111-111111111104"),
        [It],
        [(SystemRole.DepartmentHead, It)]);

    private static VisibilityActor Director() => new(
        Guid.Parse("11111111-1111-1111-1111-111111111102"),
        [],
        [(SystemRole.Director, null)]);

    private static VisibilityActor Pm() => new(
        Guid.Parse("11111111-1111-1111-1111-111111111103"),
        [],
        [(SystemRole.ProjectManager, null)]);

    private static WorkTask Task(
        Guid dept,
        WorkTaskStatus status,
        Guid? assignee = null,
        Guid? projectId = null) => new()
    {
        Id = Guid.NewGuid(),
        Title = "t",
        Purpose = "p",
        DoneCriteria = "d",
        DepartmentId = dept,
        Status = status,
        AssigneeId = assignee,
        ProjectId = projectId
    };

    [Fact]
    public void Specialist_sees_own_task_on_board()
    {
        var task = Task(It, WorkTaskStatus.Doing, SpecDual);
        _policy.CanViewTask(task, DualSpecialist()).Should().BeTrue();
    }

    [Fact]
    public void Specialist_sees_unassigned_backlog()
    {
        var task = Task(It, WorkTaskStatus.Backlog, assignee: null);
        _policy.CanViewTask(task, DualSpecialist()).Should().BeTrue();
    }

    [Fact]
    public void Specialist_does_not_see_colleagues_doing()
    {
        var task = Task(It, WorkTaskStatus.Doing, SpecIt);
        _policy.CanViewTask(task, DualSpecialist()).Should().BeFalse();
    }

    [Fact]
    public void Specialist_does_not_see_colleagues_done()
    {
        var task = Task(It, WorkTaskStatus.Done, SpecIt);
        _policy.CanViewTask(task, DualSpecialist()).Should().BeFalse();
    }

    [Fact]
    public void Specialist_cannot_open_foreign_department()
    {
        var foreign = Guid.NewGuid();
        _policy.CanOpenDepartment(foreign, DualSpecialist()).Should().BeFalse();
    }

    [Fact]
    public void Dual_specialist_can_open_both_departments()
    {
        var actor = DualSpecialist();
        _policy.CanOpenDepartment(It, actor).Should().BeTrue();
        _policy.CanOpenDepartment(Kipia, actor).Should().BeTrue();
    }

    [Fact]
    public void Head_sees_all_department_tasks()
    {
        var colleagues = Task(It, WorkTaskStatus.Doing, SpecIt);
        _policy.CanViewTask(colleagues, HeadIt()).Should().BeTrue();
    }

    [Fact]
    public void Director_cannot_open_department_board()
    {
        _policy.CanOpenDepartment(It, Director()).Should().BeFalse();
    }

    [Fact]
    public void Director_cannot_view_task_card()
    {
        var task = Task(It, WorkTaskStatus.Doing, SpecIt);
        _policy.CanViewTask(task, Director()).Should().BeFalse();
    }

    [Fact]
    public void Pm_sees_project_tasks()
    {
        var task = Task(It, WorkTaskStatus.Backlog, projectId: Guid.NewGuid());
        _policy.CanViewTask(task, Pm()).Should().BeTrue();
    }

    [Fact]
    public void MyDay_only_own_assignee()
    {
        var own = Task(Kipia, WorkTaskStatus.Doing, SpecDual);
        var other = Task(Kipia, WorkTaskStatus.Doing, Other);
        var actor = DualSpecialist();
        _policy.CanViewTask(own, actor, VisibilityContext.MyDay).Should().BeTrue();
        _policy.CanViewTask(other, actor, VisibilityContext.MyDay).Should().BeFalse();
    }

    [Fact]
    public void Expired_role_is_not_in_actor_list_semantics_covered_by_IsActiveAt()
    {
        var assignment = new UserRoleAssignment
        {
            Role = SystemRole.Specialist,
            ScopeDepartmentId = It,
            ValidFrom = DateTime.UtcNow.AddYears(-2),
            ValidTo = DateTime.UtcNow.AddDays(-1)
        };
        assignment.IsActiveAt(DateTime.UtcNow).Should().BeFalse();
    }
}
