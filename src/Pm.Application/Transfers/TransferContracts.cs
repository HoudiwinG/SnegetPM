using Pm.Domain.Enums;

namespace Pm.Application.Transfers;

public sealed record CreateTransferRequest(
    Guid ToDepartmentId,
    Guid? TargetAssigneeId,
    string Reason);

public sealed record ReviewTransferRequest(string? ReviewComment);

public sealed record TransferDto(
    Guid Id,
    Guid TaskId,
    string Status,
    Guid FromDepartmentId,
    string? FromDepartmentCode,
    Guid ToDepartmentId,
    string? ToDepartmentCode,
    Guid InitiatorUserId,
    string? InitiatorLogin,
    Guid? TargetAssigneeId,
    string Reason,
    string? SourceReviewComment,
    string? TargetReviewComment,
    DateTime CreatedAt,
    DateTime? SourceReviewedAt,
    DateTime? TargetReviewedAt,
    DateTime? CompletedAt);

public sealed record TimelineItemDto(
    DateTime OccurredAt,
    string Type,
    string Summary,
    string? ActorLogin,
    object? Details);

public interface ITransferService
{
    Task<TransferDto> RequestAsync(Guid taskId, CreateTransferRequest request, Guid actorUserId, CancellationToken ct = default);
    Task<TransferDto> ApproveSourceAsync(Guid transferId, Guid actorUserId, CancellationToken ct = default);
    Task<TransferDto> RejectSourceAsync(Guid transferId, ReviewTransferRequest request, Guid actorUserId, CancellationToken ct = default);
    Task<TransferDto> ApproveTargetAsync(Guid transferId, Guid actorUserId, CancellationToken ct = default);
    Task<TransferDto> RejectTargetAsync(Guid transferId, ReviewTransferRequest request, Guid actorUserId, CancellationToken ct = default);
    Task<IReadOnlyList<TransferDto>> GetQueueAsync(Guid actorUserId, CancellationToken ct = default);
}

public interface ITimelineService
{
    Task<IReadOnlyList<TimelineItemDto>> GetTimelineAsync(Guid taskId, Guid actorUserId, CancellationToken ct = default);
}
