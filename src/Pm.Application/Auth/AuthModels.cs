namespace Pm.Application.Auth;

public sealed record LoginRequest(string Login, string Password);

public sealed record LoginResponse(
    string AccessToken,
    DateTime ExpiresAtUtc,
    CurrentUserDto User);

public sealed record CurrentUserDto(
    Guid Id,
    string Login,
    string DisplayName,
    string Email,
    IReadOnlyList<string> DepartmentCodes,
    IReadOnlyList<Guid> DepartmentIds,
    IReadOnlyList<RoleScopeDto> Roles,
    IReadOnlyList<string> Permissions);

public sealed record RoleScopeDto(string Role, Guid? ScopeDepartmentId, string? ScopeDepartmentCode);

public sealed class JwtOptions
{
    public const string SectionName = "Jwt";
    public string Issuer { get; set; } = "sneget-pms";
    public string Audience { get; set; } = "sneget-pms-web";
    public string Key { get; set; } = string.Empty;
    public int ExpirationMinutes { get; set; } = 480;
}
