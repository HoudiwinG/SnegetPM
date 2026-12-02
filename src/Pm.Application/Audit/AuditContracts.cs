using Pm.Application.Auth;

namespace Pm.Application.Audit;

public sealed record AuditEventDto(
    Guid Id,
    DateTime OccurredAt,
    Guid? ActorUserId,
    string ActorLogin,
    string Action,
    string Category,
    string Summary,
    string? DetailsJson,
    string? IpAddress);

public interface IAuditService
{
    Task WriteAsync(
        string action,
        string category,
        string summary,
        Guid? actorUserId = null,
        string? actorLogin = null,
        string? detailsJson = null,
        string? ipAddress = null,
        CancellationToken ct = default);

    Task<IReadOnlyList<AuditEventDto>> ListAsync(int take = 100, CancellationToken ct = default);
}
