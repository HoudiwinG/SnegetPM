using System.DirectoryServices.Protocols;
using System.Net;
using System.Text;
using Microsoft.Extensions.Logging;
using Pm.Application.Common;
using Pm.Infrastructure.Integrations;

namespace Pm.Infrastructure.Auth;

public sealed record LdapUserInfo(
    string Login,
    string DisplayName,
    string Email,
    string DistinguishedName);

public sealed class LdapCredentialValidator(
    IRuntimeIntegrationOptions settings,
    ILogger<LdapCredentialValidator> logger)
{
    public async Task<LdapUserInfo?> ValidateAsync(string samAccountName, string password, CancellationToken ct = default)
    {
        var options = await settings.ResolveLdapOptionsAsync(ct);

        if (!options.Enabled)
            return null;

        if (string.IsNullOrWhiteSpace(samAccountName))
            return null;
        if (string.IsNullOrWhiteSpace(password))
            return null;
        if (string.IsNullOrWhiteSpace(options.Host) || string.IsNullOrWhiteSpace(options.SearchBase))
            throw new AppException("LDAP не настроен (host/searchBase).", 500);

        var identifier = new LdapDirectoryIdentifier(options.Host, options.Port);
        var filter = $"({EscapeLdapFilterValue(options.UsernameAttribute)}={EscapeLdapFilterValue(samAccountName)})";
        var attrs = new[] { "displayName", "mail", "distinguishedName" };
        var request = new SearchRequest(options.SearchBase, filter, SearchScope.Subtree, attrs);
        var ldapTimeout = TimeSpan.FromSeconds(3);

        var lastBindEx = default(Exception);
        var bindUserCandidates = GetServiceBindUserCandidates(options).Distinct().ToArray();
        logger.LogWarning("LDAP service bind candidates for user='{BindUser}': {Candidates}.", options.BindUser, string.Join(" | ", bindUserCandidates));

        foreach (var bindUserCandidate in bindUserCandidates)
        {
            try
            {
                using var bindConn = CreateConnection(identifier, options, bindUserCandidate, options.BindPassword, ldapTimeout);
                bindConn.Bind();

                var response = (SearchResponse)bindConn.SendRequest(request);
                if (response.Entries.Count == 0)
                {
                    logger.LogWarning("LDAP user not found (host={Host}, samAccountName={SamAccountName}, searchBase={Base}, filter={Filter}).",
                        options.Host, samAccountName, options.SearchBase, filter);
                    return null;
                }

                var entry = response.Entries[0];
                var dn = entry.DistinguishedName;
                if (string.IsNullOrWhiteSpace(dn))
                    return null;

                var displayName = GetString(entry, "displayName") ?? samAccountName;
                var email = GetString(entry, "mail") ?? $"{samAccountName}@ldap.local";

                using var userConn = CreateConnection(identifier, options, dn, password, ldapTimeout);
                userConn.Bind();

                return new LdapUserInfo(samAccountName, displayName, email, dn);
            }
            catch (Exception ex)
            {
                lastBindEx = ex;
                logger.LogWarning(ex, "LDAP service bind failed (host={Host}, bindUser={BindUser}).", options.Host, bindUserCandidate);
                if (IsServerUnavailable(ex))
                {
                    logger.LogWarning("LDAP server is unreachable (host={Host}:{Port}); skipping remaining bind formats.", options.Host, options.Port);
                    break;
                }
            }
        }

        logger.LogWarning(lastBindEx, "LDAP auth failed (all service bind candidates rejected, host={Host}).", options.Host);
        return null;
    }

    private static LdapConnection CreateConnection(LdapDirectoryIdentifier identifier, LdapOptions options, string userName, string secret, TimeSpan timeout)
    {
        var connection = new LdapConnection(identifier)
        {
            AuthType = AuthType.Basic,
            Timeout = timeout
        };
        connection.SessionOptions.ProtocolVersion = 3;
        connection.SessionOptions.SecureSocketLayer = options.UseSsl;
        connection.Credential = new NetworkCredential(userName, secret);
        return connection;
    }

    private static bool IsServerUnavailable(Exception ex)
    {
        for (var current = ex; current is not null; current = current.InnerException)
        {
            if (current is LdapException ldapEx && ldapEx.ErrorCode is 81 or 82)
                return true;

            var message = current.Message;
            if (message.Contains("unavailable", StringComparison.OrdinalIgnoreCase)
                || message.Contains("No route", StringComparison.OrdinalIgnoreCase)
                || message.Contains("timed out", StringComparison.OrdinalIgnoreCase))
                return true;
        }

        return false;
    }

    private static IEnumerable<string> GetServiceBindUserCandidates(LdapOptions options)
    {
        if (string.IsNullOrWhiteSpace(options.BindUser))
            yield break;

        yield return options.BindUser;

        if (options.BindUser.Contains('@') || options.BindUser.Contains('\\'))
            yield break;

        var domain = GetDomainFromSearchBase(options.SearchBase);
        if (!string.IsNullOrWhiteSpace(domain))
            yield return $"{options.BindUser}@{domain}";

        var netbios = GetNetbiosFromSearchBase(options.SearchBase);
        if (!string.IsNullOrWhiteSpace(netbios))
            yield return $"{netbios}\\{options.BindUser}";
    }

    private static string? GetDomainFromSearchBase(string searchBase)
    {
        var parts = searchBase.Split(',', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries);
        var dcValues = parts
            .Select(p => p.Trim())
            .Where(p => p.StartsWith("dc=", StringComparison.OrdinalIgnoreCase))
            .Select(p => p["dc=".Length..])
            .ToArray();

        return dcValues.Length >= 2 ? string.Join('.', dcValues) : null;
    }

    private static string? GetNetbiosFromSearchBase(string searchBase)
    {
        var parts = searchBase.Split(',', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries);
        var firstDc = parts
            .Select(p => p.Trim())
            .FirstOrDefault(p => p.StartsWith("dc=", StringComparison.OrdinalIgnoreCase));
        if (string.IsNullOrWhiteSpace(firstDc))
            return null;

        return firstDc["dc=".Length..].ToUpperInvariant();
    }

    private static string? GetString(SearchResultEntry entry, string attr)
    {
        try
        {
            if (!entry.Attributes.Contains(attr))
                return null;
            var values = entry.Attributes[attr];
            if (values is null || values.Count == 0)
                return null;
            return values[0]?.ToString();
        }
        catch
        {
            return null;
        }
    }

    private static string EscapeLdapFilterValue(string value)
    {
        var sb = new StringBuilder(value.Length);
        foreach (var c in value)
        {
            sb.Append(c switch
            {
                '\\' => "\\5c",
                '*' => "\\2a",
                '(' => "\\28",
                ')' => "\\29",
                '\0' => "\\00",
                _ => c.ToString()
            });
        }
        return sb.ToString();
    }
}
