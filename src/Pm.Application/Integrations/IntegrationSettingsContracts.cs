namespace Pm.Application.Integrations;

public interface IIntegrationSettingsService
{
    Task<LdapSettingsDto> GetLdapAsync(CancellationToken ct = default);
    Task<LdapSettingsDto> SaveLdapAsync(LdapSettingsUpdateRequest request, CancellationToken ct = default);
    Task<SmtpSettingsDto> GetSmtpAsync(CancellationToken ct = default);
    Task<SmtpSettingsDto> SaveSmtpAsync(SmtpSettingsUpdateRequest request, CancellationToken ct = default);
}

public sealed record LdapSettingsDto(
    bool Enabled,
    string ConnectionString,
    string Host,
    int Port,
    bool UseSsl,
    string SearchBase,
    string BindUser,
    bool BindPasswordSet,
    string UsernameAttribute,
    bool AutoProvision);

public sealed record LdapSettingsUpdateRequest(
    bool Enabled,
    string? ConnectionString,
    string? Host,
    int? Port,
    bool? UseSsl,
    string? SearchBase,
    string? BindUser,
    string? BindPassword,
    string? UsernameAttribute,
    bool? AutoProvision);

public sealed record SmtpSettingsDto(
    bool Enabled,
    string ConnectionString,
    string Host,
    int Port,
    bool UseSsl,
    string? UserName,
    bool PasswordSet,
    string FromAddress,
    string FromDisplayName);

public sealed record SmtpSettingsUpdateRequest(
    bool Enabled,
    string? ConnectionString,
    string? Host,
    int? Port,
    bool? UseSsl,
    string? UserName,
    string? Password,
    string? FromAddress,
    string? FromDisplayName);
