using System.Text.Json;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Options;
using Pm.Application.Common;
using Pm.Application.Integrations;
using Pm.Domain.Entities;
using Pm.Infrastructure.Auth;
using Pm.Infrastructure.Notifications;
using Pm.Infrastructure.Persistence;

namespace Pm.Infrastructure.Integrations;

public interface IRuntimeIntegrationOptions
{
    Task<LdapOptions> ResolveLdapOptionsAsync(CancellationToken ct = default);
    Task<SmtpOptions> ResolveSmtpOptionsAsync(CancellationToken ct = default);
}

public sealed class IntegrationSettingsService(
    AppDbContext db,
    IOptions<LdapOptions> ldapDefaults,
    IOptions<SmtpOptions> smtpDefaults) : IIntegrationSettingsService, IRuntimeIntegrationOptions
{
    public const string LdapPolicyKey = "Integration.Ldap";
    public const string SmtpPolicyKey = "Integration.Smtp";

    private static readonly JsonSerializerOptions JsonOpts = new()
    {
        PropertyNamingPolicy = JsonNamingPolicy.CamelCase,
        WriteIndented = false
    };

    public async Task<LdapSettingsDto> GetLdapAsync(CancellationToken ct = default)
    {
        var opts = await ResolveLdapOptionsAsync(ct);
        return ToDto(opts);
    }

    public async Task<LdapSettingsDto> SaveLdapAsync(LdapSettingsUpdateRequest request, CancellationToken ct = default)
    {
        var current = await ResolveLdapOptionsAsync(ct);
        ApplyLdapUpdate(current, request);
        await UpsertPolicyAsync(LdapPolicyKey, JsonSerializer.Serialize(current, JsonOpts), "Настройки LDAP", ct);
        return ToDto(current);
    }

    public async Task<SmtpSettingsDto> GetSmtpAsync(CancellationToken ct = default)
    {
        var opts = await ResolveSmtpOptionsAsync(ct);
        return ToDto(opts);
    }

    public async Task<SmtpSettingsDto> SaveSmtpAsync(SmtpSettingsUpdateRequest request, CancellationToken ct = default)
    {
        var current = await ResolveSmtpOptionsAsync(ct);
        ApplySmtpUpdate(current, request);
        await UpsertPolicyAsync(SmtpPolicyKey, JsonSerializer.Serialize(current, JsonOpts), "Настройки SMTP", ct);
        return ToDto(current);
    }

    public async Task<LdapOptions> ResolveLdapOptionsAsync(CancellationToken ct = default)
    {
        var stored = await LoadStoredAsync<LdapOptions>(LdapPolicyKey, ct);
        if (stored is not null) return stored;

        var d = ldapDefaults.Value;
        return new LdapOptions
        {
            Enabled = d.Enabled,
            Host = d.Host,
            Port = d.Port,
            UseSsl = d.UseSsl,
            BindUser = d.BindUser,
            BindPassword = d.BindPassword,
            SearchBase = d.SearchBase,
            UsernameAttribute = d.UsernameAttribute,
            AutoProvision = d.AutoProvision
        };
    }

    public async Task<SmtpOptions> ResolveSmtpOptionsAsync(CancellationToken ct = default)
    {
        var stored = await LoadStoredAsync<SmtpOptions>(SmtpPolicyKey, ct);
        if (stored is not null) return stored;

        var d = smtpDefaults.Value;
        return new SmtpOptions
        {
            Enabled = d.Enabled,
            Host = d.Host,
            Port = d.Port,
            UseSsl = d.UseSsl,
            UserName = d.UserName,
            Password = d.Password,
            FromAddress = d.FromAddress,
            FromDisplayName = d.FromDisplayName
        };
    }

    private async Task<T?> LoadStoredAsync<T>(string key, CancellationToken ct) where T : class
    {
        var raw = await db.SystemPolicies.AsNoTracking()
            .Where(p => p.Key == key)
            .Select(p => p.Value)
            .FirstOrDefaultAsync(ct);
        if (string.IsNullOrWhiteSpace(raw)) return null;
        try
        {
            return JsonSerializer.Deserialize<T>(raw, JsonOpts);
        }
        catch
        {
            return null;
        }
    }

    private async Task UpsertPolicyAsync(string key, string value, string description, CancellationToken ct)
    {
        if (value.Length > 1000)
            throw new AppException("Слишком длинные настройки (лимит 1000 символов). Упростите поля.");

        var policy = await db.SystemPolicies.FirstOrDefaultAsync(p => p.Key == key, ct);
        if (policy is null)
        {
            db.SystemPolicies.Add(new SystemPolicy
            {
                Key = key,
                Value = value,
                Description = description
            });
        }
        else
        {
            policy.Value = value;
            policy.Description = description;
        }

        await db.SaveChangesAsync(ct);
    }

    private static void ApplyLdapUpdate(LdapOptions current, LdapSettingsUpdateRequest request)
    {
        current.Enabled = request.Enabled;

        if (!string.IsNullOrWhiteSpace(request.ConnectionString)
            && TryParseLdapConnection(request.ConnectionString, out var host, out var port, out var ssl))
        {
            current.Host = host;
            current.Port = port;
            current.UseSsl = ssl;
        }
        else
        {
            if (!string.IsNullOrWhiteSpace(request.Host))
                current.Host = request.Host.Trim();
            if (request.Port is int p && p > 0)
                current.Port = p;
            if (request.UseSsl is bool useSsl)
                current.UseSsl = useSsl;
        }

        if (request.SearchBase is not null)
            current.SearchBase = request.SearchBase.Trim();
        if (request.BindUser is not null)
            current.BindUser = request.BindUser.Trim();
        if (request.BindPassword is not null)
            current.BindPassword = request.BindPassword;
        if (!string.IsNullOrWhiteSpace(request.UsernameAttribute))
            current.UsernameAttribute = request.UsernameAttribute.Trim();
        if (request.AutoProvision is bool auto)
            current.AutoProvision = auto;
    }

    private static void ApplySmtpUpdate(SmtpOptions current, SmtpSettingsUpdateRequest request)
    {
        current.Enabled = request.Enabled;

        if (!string.IsNullOrWhiteSpace(request.ConnectionString)
            && TryParseSmtpConnection(request.ConnectionString, out var host, out var port, out var ssl))
        {
            current.Host = host;
            current.Port = port;
            current.UseSsl = ssl;
        }
        else
        {
            if (!string.IsNullOrWhiteSpace(request.Host))
                current.Host = request.Host.Trim();
            if (request.Port is int p && p > 0)
                current.Port = p;
            if (request.UseSsl is bool useSsl)
                current.UseSsl = useSsl;
        }

        if (request.UserName is not null)
            current.UserName = string.IsNullOrWhiteSpace(request.UserName) ? null : request.UserName.Trim();
        if (request.Password is not null)
            current.Password = request.Password;
        if (request.FromAddress is not null)
            current.FromAddress = request.FromAddress.Trim();
        if (request.FromDisplayName is not null)
            current.FromDisplayName = request.FromDisplayName.Trim();
    }

    private static LdapSettingsDto ToDto(LdapOptions o) => new(
        o.Enabled,
        BuildLdapConnectionString(o.Host, o.Port, o.UseSsl),
        o.Host,
        o.Port,
        o.UseSsl,
        o.SearchBase,
        o.BindUser,
        !string.IsNullOrEmpty(o.BindPassword),
        o.UsernameAttribute,
        o.AutoProvision);

    private static SmtpSettingsDto ToDto(SmtpOptions o) => new(
        o.Enabled,
        BuildSmtpConnectionString(o.Host, o.Port, o.UseSsl),
        o.Host,
        o.Port,
        o.UseSsl,
        o.UserName,
        !string.IsNullOrEmpty(o.Password),
        o.FromAddress,
        o.FromDisplayName);

    public static string BuildLdapConnectionString(string host, int port, bool useSsl)
    {
        if (string.IsNullOrWhiteSpace(host)) return string.Empty;
        var scheme = useSsl ? "ldaps" : "ldap";
        return $"{scheme}://{host}:{port}";
    }

    public static string BuildSmtpConnectionString(string host, int port, bool useSsl)
    {
        if (string.IsNullOrWhiteSpace(host)) return string.Empty;
        var scheme = useSsl ? "smtps" : "smtp";
        return $"{scheme}://{host}:{port}";
    }

    public static bool TryParseLdapConnection(string raw, out string host, out int port, out bool useSsl)
    {
        host = "";
        port = 389;
        useSsl = false;
        var s = raw.Trim();
        if (s.StartsWith("ldaps://", StringComparison.OrdinalIgnoreCase))
        {
            useSsl = true;
            port = 636;
            s = s["ldaps://".Length..];
        }
        else if (s.StartsWith("ldap://", StringComparison.OrdinalIgnoreCase))
        {
            s = s["ldap://".Length..];
        }

        var parts = s.Split(':', 2);
        host = parts[0].Trim();
        if (parts.Length > 1 && int.TryParse(parts[1].Trim().TrimEnd('/'), out var p))
            port = p;
        return !string.IsNullOrWhiteSpace(host);
    }

    public static bool TryParseSmtpConnection(string raw, out string host, out int port, out bool useSsl)
    {
        host = "";
        port = 25;
        useSsl = false;
        var s = raw.Trim();
        if (s.StartsWith("smtps://", StringComparison.OrdinalIgnoreCase))
        {
            useSsl = true;
            port = 465;
            s = s["smtps://".Length..];
        }
        else if (s.StartsWith("smtp://", StringComparison.OrdinalIgnoreCase))
        {
            s = s["smtp://".Length..];
        }

        var parts = s.Split(':', 2);
        host = parts[0].Trim();
        if (parts.Length > 1 && int.TryParse(parts[1].Trim().TrimEnd('/'), out var p))
            port = p;
        return !string.IsNullOrWhiteSpace(host);
    }
}
