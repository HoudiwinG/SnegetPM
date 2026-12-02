namespace Pm.Application.Comments;

public sealed record CreateCommentRequest(string Body);

public sealed record CommentDto(
    Guid Id,
    Guid TaskId,
    Guid AuthorUserId,
    string AuthorLogin,
    string Body,
    DateTime CreatedAt);

public sealed record NotificationDto(
    Guid Id,
    string Title,
    string Body,
    string? Link,
    bool IsRead,
    DateTime CreatedAt,
    Guid? RelatedTaskId,
    Guid? ActorUserId = null,
    string? ActorDisplayName = null,
    string? ActorLogin = null,
    string? SourceKind = null);

public interface ICommentService
{
    Task<CommentDto> AddAsync(Guid taskId, CreateCommentRequest request, Guid actorUserId, CancellationToken ct = default);
    Task<IReadOnlyList<CommentDto>> ListAsync(Guid taskId, Guid actorUserId, CancellationToken ct = default);
}

public interface INotificationService
{
    Task<IReadOnlyList<NotificationDto>> ListMineAsync(Guid actorUserId, bool unreadOnly = false, CancellationToken ct = default);
    Task MarkReadAsync(Guid notificationId, Guid actorUserId, CancellationToken ct = default);
}
