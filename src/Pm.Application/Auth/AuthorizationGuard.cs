using Pm.Application.Common;
using Pm.Application.Visibility;
using Pm.Domain.Auth;

namespace Pm.Application.Auth;

public static class AuthorizationGuard
{
    public static void Ensure(VisibilityActor actor, string permission, Guid? departmentId = null, string? message = null)
    {
        if (Allows(actor, permission, departmentId))
            return;
        throw new AppException(message ?? "Недостаточно прав.", 403);
    }

    public static bool Allows(VisibilityActor actor, string permission, Guid? departmentId = null) =>
        actor.IsAdmin || actor.HasPermission(permission, departmentId);

    public static void EnsureAdmin(VisibilityActor actor, string? message = null) =>
        Ensure(actor, PermissionKeys.AccessAdminUi, message: message ?? "Только Admin.");

    public static void EnsureViewAudit(VisibilityActor actor) =>
        Ensure(actor, PermissionKeys.ViewAudit, message: "Нет права ViewAudit.");
}
