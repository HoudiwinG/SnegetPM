using Microsoft.EntityFrameworkCore;
using Pm.Application.Auth;
using Pm.Application.Visibility;
using Pm.Infrastructure.Persistence;

namespace Pm.Infrastructure.Auth;

public interface IAuthService
{
    Task<LoginResponse?> LoginAsync(LoginRequest request, CancellationToken ct = default);
    Task<CurrentUserDto?> GetCurrentUserAsync(Guid userId, CancellationToken ct = default);
    Task<VisibilityActor?> GetActorAsync(Guid userId, CancellationToken ct = default);
}

public sealed class AuthService(
    AppDbContext db,
    IJwtTokenService jwt,
    LdapCredentialValidator ldap,
    IPermissionResolver permissions)
    : IAuthService
{
    public async Task<LoginResponse?> LoginAsync(LoginRequest request, CancellationToken ct = default)
    {
        var login = request.Login.Trim();

        if (ldap != null)
        {
            var ldapUser = await ldap.ValidateAsync(login, request.Password, ct);
            if (ldapUser is not null)
            {
                var user = await db.Users
                    .Include(u => u.Departments).ThenInclude(d => d.Department)
                    .Include(u => u.RoleAssignments).ThenInclude(r => r.ScopeDepartment)
                    .FirstOrDefaultAsync(u => u.Login == login && u.IsActive, ct);

                if (user is null)
                {
                    user = new Pm.Domain.Entities.User
                    {
                        Login = login,
                        DisplayName = ldapUser.DisplayName,
                        Email = ldapUser.Email,
                        PasswordHash = PasswordSecurity.LdapProvisionedMarker,
                        IsActive = true,
                        CreatedAt = DateTime.UtcNow
                    };
                    db.Users.Add(user);
                    await db.SaveChangesAsync(ct);

                    user = await db.Users
                        .Include(u => u.Departments).ThenInclude(d => d.Department)
                        .Include(u => u.RoleAssignments).ThenInclude(r => r.ScopeDepartment)
                        .FirstOrDefaultAsync(u => u.Id == user.Id && u.IsActive, ct);
                }

                if (user is null)
                    return null;

                var ldapMemberships = user.Departments.Where(m => m.IsActive).ToList();
                var ldapRoles = user.RoleAssignments.Where(r => r.IsActiveAt(DateTime.UtcNow)).ToList();
                var (ldapToken, ldapExpires) = jwt.CreateToken(user, ldapMemberships, ldapRoles);
                return new LoginResponse(ldapToken, ldapExpires, await MapUserAsync(user, ldapMemberships, ldapRoles, ct));
            }
        }

        var localUser = await db.Users
            .Include(u => u.Departments).ThenInclude(d => d.Department)
            .Include(u => u.RoleAssignments).ThenInclude(r => r.ScopeDepartment)
            .FirstOrDefaultAsync(u => u.Login == login && u.IsActive, ct);

        if (localUser is null)
            return null;

        if (!PasswordSecurity.IsLocalAccount(localUser.PasswordHash))
            return null;

        if (!PasswordSecurity.VerifyPassword(localUser, request.Password))
            return null;

        var memberships = localUser.Departments.Where(m => m.IsActive).ToList();
        var roles = localUser.RoleAssignments.Where(r => r.IsActiveAt(DateTime.UtcNow)).ToList();
        var (token, expires) = jwt.CreateToken(localUser, memberships, roles);
        return new LoginResponse(token, expires, await MapUserAsync(localUser, memberships, roles, ct));
    }

    public async Task<CurrentUserDto?> GetCurrentUserAsync(Guid userId, CancellationToken ct = default)
    {
        var user = await db.Users
            .Include(u => u.Departments).ThenInclude(d => d.Department)
            .Include(u => u.RoleAssignments).ThenInclude(r => r.ScopeDepartment)
            .FirstOrDefaultAsync(u => u.Id == userId && u.IsActive, ct);

        if (user is null)
            return null;

        var memberships = user.Departments.Where(m => m.IsActive).ToList();
        var roles = user.RoleAssignments.Where(r => r.IsActiveAt(DateTime.UtcNow)).ToList();
        return await MapUserAsync(user, memberships, roles, ct);
    }

    public async Task<VisibilityActor?> GetActorAsync(Guid userId, CancellationToken ct = default)
    {
        var user = await db.Users
            .Include(u => u.Departments)
            .Include(u => u.RoleAssignments)
            .FirstOrDefaultAsync(u => u.Id == userId && u.IsActive, ct);

        if (user is null)
            return null;

        var now = DateTime.UtcNow;
        var resolved = await permissions.ResolveAsync(userId, ct);
        return new VisibilityActor(
            user.Id,
            user.Departments.Where(m => m.IsActive).Select(m => m.DepartmentId).ToList(),
            user.RoleAssignments.Where(r => r.IsActiveAt(now))
                .Select(r => (r.Role, r.ScopeDepartmentId))
                .ToList(),
            resolved.Global,
            resolved.ByDepartment);
    }

    private async Task<CurrentUserDto> MapUserAsync(
        Domain.Entities.User user,
        List<Domain.Entities.UserDepartment> memberships,
        List<Domain.Entities.UserRoleAssignment> roles,
        CancellationToken ct)
    {
        var resolved = await permissions.ResolveAsync(user.Id, ct);
        var flat = resolved.Global
            .Concat(resolved.ByDepartment.SelectMany(kv => kv.Value))
            .Distinct()
            .OrderBy(x => x)
            .ToList();

        return new CurrentUserDto(
            user.Id,
            user.Login,
            user.DisplayName,
            user.Email,
            memberships.Select(m => m.Department.Code).OrderBy(c => c).ToList(),
            memberships.Select(m => m.DepartmentId).ToList(),
            roles.Select(r => new RoleScopeDto(
                r.Role.ToString(),
                r.ScopeDepartmentId,
                r.ScopeDepartment?.Code)).ToList(),
            flat);
    }
}
