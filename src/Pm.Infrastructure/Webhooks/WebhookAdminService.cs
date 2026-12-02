using System.Net.Http.Json;
using System.Text.Json;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;
using Pm.Application.Common;
using Pm.Application.Webhooks;
using Pm.Domain.Entities;
using Pm.Infrastructure.Persistence;

namespace Pm.Infrastructure.Webhooks;

public sealed class WebhookAdminService(AppDbContext db) : IWebhookAdminService
{
    public async Task<IReadOnlyList<WebhookSubscriptionDto>> ListAsync(CancellationToken ct = default)
    {
        var list = await db.WebhookSubscriptions.AsNoTracking()
            .OrderByDescending(w => w.CreatedAt)
            .ToListAsync(ct);
        return list.Select(Map).ToList();
    }

    public async Task<WebhookSubscriptionDto> CreateAsync(CreateWebhookRequest request, CancellationToken ct = default)
    {
        if (string.IsNullOrWhiteSpace(request.Url) || !Uri.TryCreate(request.Url.Trim(), UriKind.Absolute, out var uri)
            || (uri.Scheme != Uri.UriSchemeHttp && uri.Scheme != Uri.UriSchemeHttps))
            throw new AppException("Укажите корректный http(s) Url.");

        var events = (request.Events ?? Array.Empty<string>())
            .Where(e => !string.IsNullOrWhiteSpace(e))
            .Select(e => e.Trim())
            .Distinct(StringComparer.OrdinalIgnoreCase)
            .ToList();
        if (events.Count == 0)
            throw new AppException("Укажите хотя бы одно событие (например Done, Review).");

        var entity = new WebhookSubscription
        {
            Url = request.Url.Trim(),
            Secret = string.IsNullOrWhiteSpace(request.Secret) ? null : request.Secret.Trim(),
            EventsJson = JsonSerializer.Serialize(events),
            IsActive = request.IsActive,
            CreatedAt = DateTime.UtcNow
        };
        db.WebhookSubscriptions.Add(entity);
        await db.SaveChangesAsync(ct);
        return Map(entity);
    }

    internal static WebhookSubscriptionDto Map(WebhookSubscription w)
    {
        IReadOnlyList<string> events;
        try
        {
            events = JsonSerializer.Deserialize<List<string>>(w.EventsJson) ?? new List<string>();
        }
        catch
        {
            events = Array.Empty<string>();
        }

        return new WebhookSubscriptionDto(w.Id, w.Url, w.Secret, events, w.IsActive, w.CreatedAt);
    }
}

public sealed class WebhookDispatcher(
    IServiceScopeFactory scopeFactory,
    IHttpClientFactory httpClientFactory,
    ILogger<WebhookDispatcher> logger) : IWebhookDispatcher
{
    public void DispatchTaskEvent(
        string eventName,
        Guid taskId,
        string title,
        string status,
        Guid? projectId,
        Guid departmentId)
    {
        _ = Task.Run(async () =>
        {
            try
            {
                await DispatchAsync(eventName, taskId, title, status, projectId, departmentId);
            }
            catch (Exception ex)
            {
                logger.LogWarning(ex, "Webhook dispatch failed for {Event} task {TaskId}", eventName, taskId);
            }
        });
    }

    private async Task DispatchAsync(
        string eventName,
        Guid taskId,
        string title,
        string status,
        Guid? projectId,
        Guid departmentId)
    {
        using var scope = scopeFactory.CreateScope();
        var db = scope.ServiceProvider.GetRequiredService<AppDbContext>();
        var subs = await db.WebhookSubscriptions.AsNoTracking()
            .Where(w => w.IsActive)
            .ToListAsync();

        var matching = subs.Where(w =>
        {
            try
            {
                var events = JsonSerializer.Deserialize<List<string>>(w.EventsJson) ?? new List<string>();
                return events.Any(e => string.Equals(e, eventName, StringComparison.OrdinalIgnoreCase)
                                       || string.Equals(e, "*", StringComparison.OrdinalIgnoreCase));
            }
            catch
            {
                return false;
            }
        }).ToList();

        if (matching.Count == 0) return;

        var payload = new
        {
            eventName,
            occurredAt = DateTime.UtcNow,
            task = new { id = taskId, title, status, projectId, departmentId }
        };

        var client = httpClientFactory.CreateClient("webhooks");
        foreach (var sub in matching)
        {
            try
            {
                using var request = new HttpRequestMessage(HttpMethod.Post, sub.Url);
                request.Content = JsonContent.Create(payload);
                if (!string.IsNullOrWhiteSpace(sub.Secret))
                    request.Headers.TryAddWithoutValidation("X-Webhook-Secret", sub.Secret);
                using var response = await client.SendAsync(request);
                if (!response.IsSuccessStatusCode)
                    logger.LogWarning("Webhook {Url} returned {Status}", sub.Url, (int)response.StatusCode);
            }
            catch (Exception ex)
            {
                logger.LogWarning(ex, "Webhook POST failed for {Url}", sub.Url);
            }
        }
    }
}
