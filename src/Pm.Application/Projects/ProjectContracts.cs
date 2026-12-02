namespace Pm.Application.Projects;

public sealed record CreateProjectRequest(
    string Title,
    string? Description,
    Guid? PortfolioId,
    DateTime? StartAt = null,
    DateTime? DueAt = null);

public sealed record InviteDepartmentRequest(Guid DepartmentId);

public sealed record UpdateProjectMetaRequest(
    string? RagStatus,
    bool? IsWatched,
    DateTime? StartAt = null,
    DateTime? DueAt = null,
    bool ClearStartAt = false,
    bool ClearDueAt = false,
    string? ExternalId = null,
    string? ErpMetadataJson = null,
    bool ClearExternalId = false,
    bool ClearErpMetadata = false);

public sealed record ProjectFileDto(
    Guid Id,
    string FileName,
    long SizeBytes,
    string? ContentType,
    DateTime UploadedAt);

public sealed record ProjectErpLinkDto(
    Guid ProjectId,
    string? ExternalId,
    object? ErpMetadata);

public sealed record ProjectDto(
    Guid Id,
    string Title,
    string? Description,
    string RagStatus,
    bool IsWatched,
    Guid CreatedByUserId,
    DateTime CreatedAt,
    DateTime? StartAt,
    DateTime? DueAt,
    IReadOnlyList<ProjectDepartmentDto> Departments,
    IReadOnlyList<ProjectFileDto> Files);

public sealed record ProjectDepartmentDto(
    Guid DepartmentId,
    string Code,
    string Status,
    DateTime? JoinedAt,
    Guid? RequestedByUserId = null,
    string? PendingKind = null);

public sealed record ProjectPlanDependencyDto(
    Guid Id,
    Guid PredecessorTaskId,
    Guid SuccessorTaskId,
    string Type,
    int LagDays);

public sealed record ProjectPlanTaskDto(
    Guid Id,
    Guid? ParentTaskId,
    string Wbs,
    string Title,
    string Status,
    string Priority,
    DateTime Start,
    DateTime End,
    int DurationDays,
    string? AssigneeLogin,
    string? AssigneeDisplayName,
    int Depth,
    DateTime? PlannedStart = null,
    DateTime? PlannedEnd = null);

public sealed record ProjectPlanDto(
    Guid ProjectId,
    string Title,
    DateTime? RangeStart,
    DateTime? RangeEnd,
    IReadOnlyList<ProjectPlanTaskDto> Tasks,
    IReadOnlyList<ProjectPlanDependencyDto> Dependencies);

public sealed record CreateTaskDependencyRequest(
    Guid PredecessorTaskId,
    Guid SuccessorTaskId,
    string Type,
    int LagDays = 0);

public interface IProjectService
{
    Task<ProjectDto> CreateAsync(CreateProjectRequest request, Guid actorUserId, CancellationToken ct = default);
    Task<ProjectDto> GetAsync(Guid projectId, Guid actorUserId, CancellationToken ct = default);
    Task<IReadOnlyList<ProjectDto>> ListAsync(Guid actorUserId, CancellationToken ct = default);
    Task<ProjectPlanDto> GetPlanAsync(Guid projectId, Guid actorUserId, CancellationToken ct = default);
    Task<ProjectPlanDependencyDto> AddDependencyAsync(Guid projectId, CreateTaskDependencyRequest request, Guid actorUserId, CancellationToken ct = default);
    Task DeleteDependencyAsync(Guid projectId, Guid dependencyId, Guid actorUserId, CancellationToken ct = default);
    Task<ProjectDto> InviteDepartmentAsync(Guid projectId, InviteDepartmentRequest request, Guid actorUserId, CancellationToken ct = default);
    Task<ProjectDto> AcceptInviteAsync(Guid projectId, Guid departmentId, Guid actorUserId, CancellationToken ct = default);
    Task<ProjectDto> RejectInviteAsync(Guid projectId, Guid departmentId, Guid actorUserId, CancellationToken ct = default);
    Task<ProjectDto> RequestJoinAsync(Guid projectId, Guid departmentId, Guid actorUserId, CancellationToken ct = default);
    Task<ProjectDto> ApproveJoinAsync(Guid projectId, Guid departmentId, Guid actorUserId, CancellationToken ct = default);
    Task<ProjectDto> RejectJoinAsync(Guid projectId, Guid departmentId, Guid actorUserId, CancellationToken ct = default);
    Task<ProjectDto> UpdateMetaAsync(Guid projectId, UpdateProjectMetaRequest request, Guid actorUserId, CancellationToken ct = default);
    Task<ProjectErpLinkDto> GetErpLinkAsync(Guid projectId, Guid actorUserId, CancellationToken ct = default);
    Task DeleteAsync(Guid projectId, Guid actorUserId, CancellationToken ct = default);
    Task<ProjectFileDto> UploadFileAsync(Guid projectId, Stream content, string fileName, string? contentType, Guid actorUserId, CancellationToken ct = default);
    Task<(Stream Stream, string FileName, string? ContentType)> DownloadFileAsync(Guid projectId, Guid fileId, Guid actorUserId, CancellationToken ct = default);
    Task DeleteFileAsync(Guid projectId, Guid fileId, Guid actorUserId, CancellationToken ct = default);
}
