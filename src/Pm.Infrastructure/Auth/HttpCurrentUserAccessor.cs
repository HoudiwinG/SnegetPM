using System.Security.Claims;
using Microsoft.AspNetCore.Http;
using Pm.Application.Auth;

namespace Pm.Infrastructure.Auth;

public sealed class HttpCurrentUserAccessor(IHttpContextAccessor httpContextAccessor) : ICurrentUserAccessor
{
    private ClaimsPrincipal? Principal => httpContextAccessor.HttpContext?.User;

    public bool IsAuthenticated => Principal?.Identity?.IsAuthenticated == true;

    public Guid? UserId => Principal.GetUserId();

    public IReadOnlyList<Guid> DepartmentIds => Principal.GetDepartmentIds();

    public IReadOnlyList<RoleClaim> Roles => Principal.GetRoleClaims();
}
