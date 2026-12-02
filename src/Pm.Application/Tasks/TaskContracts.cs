using Pm.Domain.Enums;

namespace Pm.Application.Tasks;

public sealed record CreateTaskRequest(
    string Title,
    string Purpose,
    string DoneCriteria,
    Guid DepartmentId,
    TaskPriority? Priority,
    Guid? AssigneeId,
    Guid? ProjectId,
    DateTime? DueAt);

public sealed record DepartmentRequestDto(
    string Title,
    string Purpose,
    string? DoneCriteria,
    Guid DepartmentId,
    TaskPriority? Priority,
    DateTime? DueAt);

public sealed record CreateSubtaskRequest(
    string Title,
    string Purpose,
    string DoneCriteria,
    TaskPriority? Priority,
    Guid? AssigneeId,
    DateTime? DueAt);

public sealed record AssignTaskRequest(Guid AssigneeId);

public sealed record TransitionTaskRequest(WorkTaskStatus ToStatus, string? Comment);

public sealed record CloseTaskRequest(
    string EffectSummary,
    string? ArtifactUrl,
    Guid? ArtifactId,
    DateTime? CompletedAtLocal);

public sealed record RejectRequestDto(string ReviewComment);

public sealed record UpdateTaskScheduleRequest(DateTime? PlannedStart, DateTime? PlannedEnd);

public sealed record TaskDto(
    Guid Id,
    string Title,
    string Purpose,
    string DoneCriteria,
    string Status,
    string Priority,
    string WorkType,
    string Source,
    Guid DepartmentId,
    string? DepartmentCode,
    Guid? ProjectId,
    Guid? ParentTaskId,
    Guid? AssigneeId,
    string? AssigneeLogin,
    Guid? RequesterUserId,
    DateTime CreatedAt,
    DateTime? DueAt,
    DateTime? CompletedAt,
    bool CompletedOvertime,
    string? ReviewComment,
    int Depth,
    int? DescendantDonePercent,
    IReadOnlyList<ArtifactDto> Artifacts,
    EffectDto? Effect,
    bool CanMutate,
    bool CanAssign,
    bool CanClose,
    bool CanTransfer,
    bool CanComment,
    bool CanClaim,
    bool CanReject,
    bool CanAddSubtask);

public sealed record ArtifactDto(
    Guid Id,
    string Kind,
    string? Url,
    string? FileName,
    string StorageState,
    long? SizeBytes = null,
    string? ContentType = null);

public sealed record EffectDto(Guid Id, string Summary, DateTime RecordedAt);

public interface ITaskService
{
    Task<TaskDto> GetAsync(Guid taskId, Guid actorUserId, CancellationToken ct = default);
    Task<TaskDto> CreateByHeadOrPmAsync(CreateTaskRequest request, Guid actorUserId, CancellationToken ct = default);
    Task<TaskDto> CreateDepartmentRequestAsync(DepartmentRequestDto request, Guid actorUserId, CancellationToken ct = default);
    Task<TaskDto> CreateSubtaskAsync(Guid parentTaskId, CreateSubtaskRequest request, Guid actorUserId, CancellationToken ct = default);
    Task<IReadOnlyList<TaskDto>> GetSubtasksAsync(Guid parentTaskId, Guid actorUserId, CancellationToken ct = default);
    Task<TaskDto> ClaimFromBacklogAsync(Guid taskId, Guid actorUserId, CancellationToken ct = default);
    Task<TaskDto> AssignAsync(Guid taskId, AssignTaskRequest request, Guid actorUserId, CancellationToken ct = default);
    Task<TaskDto> TransitionAsync(Guid taskId, TransitionTaskRequest request, Guid actorUserId, CancellationToken ct = default);
    Task<TaskDto> CloseAsync(Guid taskId, CloseTaskRequest request, Guid actorUserId, CancellationToken ct = default);
    Task<TaskDto> RejectRequestAsync(Guid taskId, RejectRequestDto request, Guid actorUserId, CancellationToken ct = default);
    Task<IReadOnlyList<TaskDto>> GetMyRequestsAsync(Guid actorUserId, CancellationToken ct = default);
    Task<TaskDto> UpdateScheduleAsync(Guid taskId, UpdateTaskScheduleRequest request, Guid actorUserId, CancellationToken ct = default);
}
