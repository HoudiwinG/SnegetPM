namespace Pm.Application.Notifications;

public interface IEmailSender
{
    bool IsEnabled { get; }
    Task SendAsync(string toEmail, string subject, string body, CancellationToken ct = default);
}

public interface IUserNotifier
{
    Task NotifyAsync(
        Guid userId,
        string title,
        string body,
        Guid? relatedTaskId = null,
        Guid? actorUserId = null,
        string? sourceKind = null,
        CancellationToken ct = default);
}
