using Microsoft.EntityFrameworkCore;
using Pm.Application.Audit;
using Pm.Domain.Entities;
using Pm.Infrastructure.Persistence;

namespace Pm.Infrastructure.Audit;

public sealed class AuditService(AppDbContext db) : IAuditService
{
    public async Task WriteAsync(
        string action,
        string category,
        string summary,
        Guid? actorUserId = null,
        string? actorLogin = null,
        string? detailsJson = null,
        string? ipAddress = null,
        CancellationToken ct = default)
    {
        db.AuditEvents.Add(new AuditEvent
        {
            OccurredAt = DateTime.UtcNow,
            ActorUserId = actorUserId,
            ActorLogin = actorLogin ?? string.Empty,
            Action = action,
            Category = category,
            Summary = summary,
            DetailsJson = detailsJson,
            IpAddress = ipAddress
        });
        await db.SaveChangesAsync(ct);
    }

    public async Task<IReadOnlyList<AuditEventDto>> ListAsync(int take = 100, CancellationToken ct = default)
    {
        take = Math.Clamp(take, 1, 500);
        return await db.AuditEvents.AsNoTracking()
            .OrderByDescending(e => e.OccurredAt)
            .Take(take)
            .Select(e => new AuditEventDto(
                e.Id, e.OccurredAt, e.ActorUserId, e.ActorLogin,
                e.Action, e.Category, e.Summary, e.DetailsJson, e.IpAddress))
            .ToListAsync(ct);
    }
}
