using System.IdentityModel.Tokens.Jwt;
using System.Security.Claims;
using System.Text;
using Microsoft.Extensions.Options;
using Microsoft.IdentityModel.Tokens;
using Pm.Application.Auth;
using Pm.Domain.Entities;

namespace Pm.Infrastructure.Auth;

public interface IJwtTokenService
{
    (string Token, DateTime ExpiresAtUtc) CreateToken(User user, IReadOnlyList<UserDepartment> memberships, IReadOnlyList<UserRoleAssignment> roles);
}

public sealed class JwtTokenService(IOptions<JwtOptions> options) : IJwtTokenService
{
    private readonly JwtOptions _options = options.Value;

    public (string Token, DateTime ExpiresAtUtc) CreateToken(
        User user,
        IReadOnlyList<UserDepartment> memberships,
        IReadOnlyList<UserRoleAssignment> roles)
    {
        var expires = DateTime.UtcNow.AddMinutes(_options.ExpirationMinutes);
        var deptIds = memberships.Where(m => m.IsActive).Select(m => m.DepartmentId).Distinct().ToList();

        var claims = new List<Claim>
        {
            new(JwtRegisteredClaimNames.Sub, user.Id.ToString()),
            new(ClaimTypes.NameIdentifier, user.Id.ToString()),
            new(ClaimTypes.Name, user.Login),
            new("display_name", user.DisplayName),
            new(PmClaimTypes.DepartmentIds, string.Join(',', deptIds))
        };

        var now = DateTime.UtcNow;
        foreach (var role in roles.Where(r => r.IsActiveAt(now)))
        {
            var value = role.ScopeDepartmentId is Guid scope
                ? $"{role.Role}:{scope}"
                : role.Role.ToString();
            claims.Add(new Claim(PmClaimTypes.RoleScope, value));
            claims.Add(new Claim(ClaimTypes.Role, role.Role.ToString()));
        }

        var key = new SymmetricSecurityKey(Encoding.UTF8.GetBytes(_options.Key));
        var creds = new SigningCredentials(key, SecurityAlgorithms.HmacSha256);
        var token = new JwtSecurityToken(
            issuer: _options.Issuer,
            audience: _options.Audience,
            claims: claims,
            expires: expires,
            signingCredentials: creds);

        return (new JwtSecurityTokenHandler().WriteToken(token), expires);
    }
}
