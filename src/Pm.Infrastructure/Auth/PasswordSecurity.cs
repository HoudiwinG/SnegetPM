using Microsoft.AspNetCore.Identity;
using Pm.Domain.Entities;

namespace Pm.Infrastructure.Auth;

public static class PasswordSecurity
{
    public const string LdapProvisionedMarker = "LDAP_PROVISIONED";

    private static readonly PasswordHasher<User> Hasher = new();

    public static bool IsLdapAccount(string? passwordHash) =>
        string.Equals(passwordHash, LdapProvisionedMarker, StringComparison.Ordinal);

    public static bool IsLocalAccount(string? passwordHash) =>
        !string.IsNullOrWhiteSpace(passwordHash) && !IsLdapAccount(passwordHash);

    public static string HashPassword(User user, string password) =>
        Hasher.HashPassword(user, password);

    public static bool VerifyPassword(User user, string password) =>
        Hasher.VerifyHashedPassword(user, user.PasswordHash ?? string.Empty, password) is not PasswordVerificationResult.Failed;
}
