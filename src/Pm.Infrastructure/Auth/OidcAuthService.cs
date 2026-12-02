using System.IdentityModel.Tokens.Jwt;
using System.Security.Claims;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Options;
using Microsoft.IdentityModel.Protocols;
using Microsoft.IdentityModel.Protocols.OpenIdConnect;
using Microsoft.IdentityModel.Tokens;
using Pm.Application.Auth;
using Pm.Application.Common;
using Pm.Infrastructure.Persistence;

namespace Pm.Infrastructure.Auth;

public sealed record OidcConfigDto(bool Enabled, string? Authority, string? ClientId, string? Audience, string? RedirectUri);

public sealed record OidcExchangeRequest(string? AccessToken, string? Login);

public interface IOidcAuthService
{
    OidcConfigDto GetConfig();
    Task<LoginResponse> ExchangeAsync(OidcExchangeRequest request, CancellationToken ct = default);
}

public sealed class OidcAuthService(
    AppDbContext db,
    IJwtTokenService jwt,
    IOptions<OidcOptions> options,
    IPermissionResolver permissions) : IOidcAuthService
{
    private readonly OidcOptions _options = options.Value;

    public OidcConfigDto GetConfig() => new(
        _options.Enabled,
        _options.Authority,
        _options.ClientId,
        _options.Audience,
        _options.RedirectUri);

    public async Task<LoginResponse> ExchangeAsync(OidcExchangeRequest request, CancellationToken ct = default)
    {
        if (!_options.Enabled)
            throw new AppException("OIDC отключён.", 404);

        string login;
        if (!string.IsNullOrWhiteSpace(request.AccessToken))
        {
            var principal = await ValidateExternalTokenAsync(request.AccessToken, ct);
            login = principal.FindFirst("preferred_username")?.Value
                    ?? principal.FindFirst(ClaimTypes.Upn)?.Value
                    ?? principal.FindFirst(ClaimTypes.Email)?.Value
                    ?? principal.FindFirst(JwtRegisteredClaimNames.Email)?.Value
                    ?? principal.FindFirst(ClaimTypes.Name)?.Value
                    ?? throw new AppException("В токене IdP нет login/email claim.", 400);
            if (login.Contains('@'))
                login = login.Split('@')[0];
        }
        else
            throw new AppException("Нужен accessToken IdP.");

        var user = await db.Users
            .Include(u => u.Departments).ThenInclude(d => d.Department)
            .Include(u => u.RoleAssignments).ThenInclude(r => r.ScopeDepartment)
            .FirstOrDefaultAsync(u => u.Login == login && u.IsActive, ct)
            ?? await db.Users
                .Include(u => u.Departments).ThenInclude(d => d.Department)
                .Include(u => u.RoleAssignments).ThenInclude(r => r.ScopeDepartment)
                .FirstOrDefaultAsync(u => u.Email == login && u.IsActive, ct);

        if (user is null)
            throw new AppException("Пользователь AD не сопоставлен с локальной учёткой. Обратитесь к Admin.", 403);

        var memberships = user.Departments.Where(m => m.IsActive).ToList();
        var roles = user.RoleAssignments.Where(r => r.IsActiveAt(DateTime.UtcNow)).ToList();
        var (token, expires) = jwt.CreateToken(user, memberships, roles);
        var resolved = await permissions.ResolveAsync(user.Id, ct);
        var flat = resolved.Global
            .Concat(resolved.ByDepartment.SelectMany(kv => kv.Value))
            .Distinct()
            .OrderBy(x => x)
            .ToList();

        return new LoginResponse(
            token,
            expires,
            new CurrentUserDto(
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
                flat));
    }

    private async Task<ClaimsPrincipal> ValidateExternalTokenAsync(string accessToken, CancellationToken ct)
    {
        if (string.IsNullOrWhiteSpace(_options.Authority))
            throw new AppException("Oidc:Authority не задан.", 500);

        var metadataAddress = _options.Authority.TrimEnd('/') + "/.well-known/openid-configuration";
        var configManager = new ConfigurationManager<OpenIdConnectConfiguration>(
            metadataAddress,
            new OpenIdConnectConfigurationRetriever());
        var oidcConfig = await configManager.GetConfigurationAsync(ct);

        var parameters = new TokenValidationParameters
        {
            ValidIssuer = oidcConfig.Issuer,
            ValidateIssuer = true,
            ValidateAudience = !string.IsNullOrWhiteSpace(_options.Audience),
            ValidAudience = _options.Audience,
            ValidateLifetime = true,
            IssuerSigningKeys = oidcConfig.SigningKeys,
            NameClaimType = "preferred_username"
        };

        var handler = new JwtSecurityTokenHandler();
        return handler.ValidateToken(accessToken, parameters, out _);
    }
}
