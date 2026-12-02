using Microsoft.EntityFrameworkCore;
using Pm.Application.Notifications;
using Pm.Domain.Entities;
using Pm.Infrastructure.Persistence;

namespace Pm.Infrastructure.Notifications;

public sealed class UserNotifier(AppDbContext db, IEmailSender email) : IUserNotifier
{
    public async Task NotifyAsync(
        Guid userId,
        string title,
        string body,
        Guid? relatedTaskId = null,
        Guid? actorUserId = null,
        string? sourceKind = null,
        CancellationToken ct = default)
    {
        string? actorName = null;
        if (actorUserId is Guid aid)
        {
            actorName = await db.Users.AsNoTracking()
                .Where(u => u.Id == aid)
                .Select(u => u.DisplayName)
                .FirstOrDefaultAsync(ct);
        }

        db.Notifications.Add(new Notification
        {
            UserId = userId,
            Title = title,
            Body = body,
            RelatedTaskId = relatedTaskId,
            ActorUserId = actorUserId,
            ActorDisplayName = actorName,
            SourceKind = sourceKind,
            CreatedAt = DateTime.UtcNow
        });

        if (email.IsEnabled)
        {
            var userEmail = await db.Users.AsNoTracking()
                .Where(u => u.Id == userId)
                .Select(u => u.Email)
                .FirstOrDefaultAsync(ct);
            if (!string.IsNullOrWhiteSpace(userEmail))
            {
                var prefix = string.IsNullOrWhiteSpace(actorName) ? "" : $"{actorName}: ";
                await email.SendAsync(userEmail, $"[Менеджер задач] {title}", prefix + body, ct);
            }
        }
    }
}
