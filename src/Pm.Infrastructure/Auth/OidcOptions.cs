namespace Pm.Infrastructure.Auth;

public sealed class OidcOptions
{
    public const string SectionName = "Oidc";

    /// <summary>Включить вход через AD/OIDC (кнопка в UI + exchange).</summary>
    public bool Enabled { get; set; }

    /// <summary>Authority IdP, напр. https://login.microsoftonline.com/{tenant}/v2.0</summary>
    public string? Authority { get; set; }

    public string? ClientId { get; set; }
    public string? Audience { get; set; }

    /// <summary>Redirect URI для SPA (информационно для UI).</summary>
    public string? RedirectUri { get; set; }

}
