using Pm.Domain.Auth;
using Pm.Domain.Entities;
using Pm.Domain.Enums;

namespace Pm.Application.Visibility;

/// <summary>
/// Политика видимости. Specialist на доске отдела — вариант C.
/// </summary>
public interface IVisibilityPolicy
{
    bool CanOpenDepartment(Guid departmentId, VisibilityActor actor);
    bool CanViewTask(WorkTask task, VisibilityActor actor, VisibilityContext context = VisibilityContext.Board);
    bool CanViewProject(Guid projectId, IReadOnlyCollection<Guid> activeDepartmentIds, VisibilityActor actor);
}

public enum VisibilityContext
{
    Board = 0,
    MyDay = 1,
    MyRequests = 2
}

public sealed class VisibilityActor
{
    public Guid UserId { get; }
    public IReadOnlyList<Guid> MembershipDepartmentIds { get; }
    public IReadOnlyList<(SystemRole Role, Guid? ScopeDepartmentId)> Roles { get; }
    public IReadOnlyList<string> GlobalPermissions { get; }
    public IReadOnlyDictionary<Guid, IReadOnlyList<string>> ScopedPermissions { get; }

    public VisibilityActor(
        Guid userId,
        IReadOnlyList<Guid> membershipDepartmentIds,
        IReadOnlyList<(SystemRole Role, Guid? ScopeDepartmentId)> roles,
        IReadOnlyList<string>? globalPermissions = null,
        IReadOnlyDictionary<Guid, IReadOnlyList<string>>? scopedPermissions = null)
    {
        UserId = userId;
        MembershipDepartmentIds = membershipDepartmentIds;
        Roles = roles;
        GlobalPermissions = globalPermissions ?? Array.Empty<string>();
        ScopedPermissions = scopedPermissions ?? new Dictionary<Guid, IReadOnlyList<string>>();
    }

    public bool HasGlobalRole(SystemRole role) =>
        Roles.Any(r => r.Role == role && r.ScopeDepartmentId is null);

    public bool HasScopedRole(SystemRole role, Guid departmentId) =>
        Roles.Any(r => r.Role == role && r.ScopeDepartmentId == departmentId);

    public bool HasPermission(string key, Guid? departmentId = null)
    {
        if (GlobalPermissions.Contains(key))
            return true;
        if (departmentId is Guid d
            && ScopedPermissions.TryGetValue(d, out var set)
            && set.Contains(key))
            return true;
        return false;
    }

    public bool IsHeadOf(Guid departmentId) =>
        HasScopedRole(SystemRole.DepartmentHead, departmentId)
        || HasPermission(PermissionKeys.ViewDepartmentBoardFull, departmentId);

    public bool IsSpecialistIn(Guid departmentId) =>
        HasScopedRole(SystemRole.Specialist, departmentId)
        || HasPermission(PermissionKeys.ViewSpecialistBoard, departmentId);

    public bool IsMemberOf(Guid departmentId) => MembershipDepartmentIds.Contains(departmentId);

    public bool IsAdmin =>
        HasGlobalRole(SystemRole.Admin) || HasPermission(PermissionKeys.AccessAdminUi);
}

public sealed class VisibilityPolicy : IVisibilityPolicy
{
    public bool CanOpenDepartment(Guid departmentId, VisibilityActor actor)
    {
        if (actor.IsAdmin || actor.HasPermission(PermissionKeys.ViewAllTasks))
            return true;

        if (actor.HasPermission(PermissionKeys.OpenDepartmentBoard, departmentId))
            return true;

        if (actor.HasGlobalRole(SystemRole.Director)
            && !actor.IsHeadOf(departmentId)
            && !actor.IsSpecialistIn(departmentId))
            return false;

        return actor.IsHeadOf(departmentId) || actor.IsSpecialistIn(departmentId);
    }

    public bool CanViewTask(WorkTask task, VisibilityActor actor, VisibilityContext context = VisibilityContext.Board)
    {
        if (actor.IsAdmin || actor.HasPermission(PermissionKeys.ViewAllTasks))
            return true;

        if (actor.HasGlobalRole(SystemRole.Director)
            && !actor.HasGlobalRole(SystemRole.ProjectManager)
            && !actor.Roles.Any(r => r.Role is SystemRole.DepartmentHead or SystemRole.Specialist)
            && !actor.IsHeadOf(task.DepartmentId)
            && !actor.IsSpecialistIn(task.DepartmentId))
            return false;

        if ((actor.HasGlobalRole(SystemRole.ProjectManager) || actor.HasPermission(PermissionKeys.ViewAllProjects))
            && task.ProjectId is not null)
            return true;

        if (actor.IsHeadOf(task.DepartmentId)
            || actor.HasPermission(PermissionKeys.ViewDepartmentBoardFull, task.DepartmentId))
            return true;

        return context switch
        {
            VisibilityContext.MyDay =>
                task.AssigneeId == actor.UserId,

            VisibilityContext.MyRequests =>
                task.RequesterUserId == actor.UserId,

            _ => CanSpecialistViewOnBoard(task, actor)
        };
    }

    public bool CanViewProject(Guid projectId, IReadOnlyCollection<Guid> activeDepartmentIds, VisibilityActor actor)
    {
        if (actor.IsAdmin
            || actor.HasGlobalRole(SystemRole.ProjectManager)
            || actor.HasPermission(PermissionKeys.ViewAllProjects)
            || actor.HasPermission(PermissionKeys.ManageProjects))
            return true;

        if (actor.HasGlobalRole(SystemRole.Director) && !actor.HasPermission(PermissionKeys.ViewAllProjects))
            return false;

        if (actor.HasPermission(PermissionKeys.JoinProjects))
        {
            return activeDepartmentIds.Any(d =>
                actor.IsHeadOf(d) || actor.IsSpecialistIn(d) || actor.IsMemberOf(d));
        }

        return actor.Roles.Any(r =>
            r.ScopeDepartmentId is Guid deptId
            && activeDepartmentIds.Contains(deptId)
            && (r.Role is SystemRole.DepartmentHead or SystemRole.Specialist));
    }

    private static bool CanSpecialistViewOnBoard(WorkTask task, VisibilityActor actor)
    {
        if (!actor.IsSpecialistIn(task.DepartmentId))
            return false;

        if (task.AssigneeId == actor.UserId)
            return true;

        if (task.AssigneeId is null
            && task.Status is WorkTaskStatus.Backlog or WorkTaskStatus.Rejected)
            return true;

        return false;
    }
}
