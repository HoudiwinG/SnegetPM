namespace Pm.Infrastructure.Auth;

public sealed class LdapOptions
{
    public const string SectionName = "Ldap";

    public bool Enabled { get; set; }

    public string Host { get; set; } = string.Empty;
    public int Port { get; set; } = 389;
    public bool UseSsl { get; set; }

    /// <summary>
    /// Учётка для LDAP bind (service account).
    /// Может быть как DN, так и UPN/DOMAIN\user — зависит от вашей AD.
    /// </summary>
    public string BindUser { get; set; } = string.Empty;
    public string BindPassword { get; set; } = string.Empty;

    /// <summary>Например: ou=users,dc=example,dc=local</summary>
    public string SearchBase { get; set; } = string.Empty;

    /// <summary>Например: sAMAccountName</summary>
    public string UsernameAttribute { get; set; } = "sAMAccountName";

    public bool AutoProvision { get; set; } = true;
}

