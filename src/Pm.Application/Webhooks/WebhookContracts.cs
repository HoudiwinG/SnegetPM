namespace Pm.Application.Webhooks;

public sealed record WebhookSubscriptionDto(
    Guid Id,
    string Url,
    string? Secret,
    IReadOnlyList<string> Events,
    bool IsActive,
    DateTime CreatedAt);

public sealed record CreateWebhookRequest(
    string Url,
    string? Secret,
    IReadOnlyList<string> Events,
    bool IsActive = true);

public interface IWebhookAdminService
{
    Task<IReadOnlyList<WebhookSubscriptionDto>> ListAsync(CancellationToken ct = default);
    Task<WebhookSubscriptionDto> CreateAsync(CreateWebhookRequest request, CancellationToken ct = default);
}

public interface IWebhookDispatcher
{
    void DispatchTaskEvent(string eventName, Guid taskId, string title, string status, Guid? projectId, Guid departmentId);
}
