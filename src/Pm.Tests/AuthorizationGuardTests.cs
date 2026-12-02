using Pm.Application.Auth;
using Pm.Application.Visibility;
using Pm.Domain.Auth;

namespace Pm.Tests;

public class AuthorizationGuardTests
{
    private static VisibilityActor Actor(params string[] globalPerms) =>
        new(
            Guid.NewGuid(),
            [],
            [],
            globalPerms,
            new Dictionary<Guid, IReadOnlyList<string>>());

    [Fact]
    public void Allows_AdminPermission()
    {
        var actor = Actor(PermissionKeys.AccessAdminUi);
        Assert.True(AuthorizationGuard.Allows(actor, PermissionKeys.ManageProjects));
    }

    [Fact]
    public void Denies_WithoutPermission()
    {
        var actor = Actor(PermissionKeys.ViewSpecialistBoard);
        Assert.False(AuthorizationGuard.Allows(actor, PermissionKeys.AssignTasks));
    }

    [Fact]
    public void Allows_ScopedPermission()
    {
        var deptId = Guid.NewGuid();
        var actor = new VisibilityActor(
            Guid.NewGuid(),
            [deptId],
            [],
            [],
            new Dictionary<Guid, IReadOnlyList<string>>
            {
                [deptId] = [PermissionKeys.AssignTasks]
            });
        Assert.True(AuthorizationGuard.Allows(actor, PermissionKeys.AssignTasks, deptId));
        Assert.False(AuthorizationGuard.Allows(actor, PermissionKeys.AssignTasks, Guid.NewGuid()));
    }

    [Fact]
    public void Ensure_Throws_WhenDenied()
    {
        var actor = Actor();
        var ex = Assert.Throws<Pm.Application.Common.AppException>(() =>
            AuthorizationGuard.Ensure(actor, PermissionKeys.ViewAudit));
        Assert.Equal(403, ex.StatusCode);
    }
}
