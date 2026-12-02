namespace Pm.Application.Reports;

public sealed record DepartmentReportDto(
    Guid DepartmentId,
    string Code,
    int Total,
    int Backlog,
    int Doing,
    int Done,
    int Rejected,
    int Overdue,
    int CompletedOvertime,
    double DonePercent);

public sealed record ProjectsReportDto(
    Guid ProjectId,
    string Title,
    string RagStatus,
    int TotalTasks,
    int DoneTasks,
    int ActiveDepartments);

public sealed record DirectorReportDto(
    IReadOnlyList<DepartmentReportDto> Departments,
    IReadOnlyList<ProjectsReportDto> Projects);

public sealed record PulsePriorityCountDto(string Priority, int Count);

public sealed record PulseWipOverflowDto(
    Guid DepartmentId,
    string DepartmentCode,
    Guid UserId,
    string Login,
    int OpenTasks,
    int WipLimit);

public sealed record PulseStaleTransferDto(
    Guid TaskId,
    string Title,
    Guid DepartmentId,
    string DepartmentCode,
    DateTime PendingSince,
    int AgeDays);

public sealed record PulseDeptWithoutHeadDto(Guid DepartmentId, string Code, string Name);

public sealed record DirectorPulseDto(
    IReadOnlyList<PulsePriorityCountDto> OverdueByPriority,
    IReadOnlyList<PulseWipOverflowDto> WipOverflow,
    IReadOnlyList<PulseStaleTransferDto> StaleTransfers,
    IReadOnlyList<PulseDeptWithoutHeadDto> DepartmentsWithoutHead);

public interface IReportService
{
    Task<DepartmentReportDto> GetDepartmentAsync(Guid departmentId, Guid actorUserId, CancellationToken ct = default);
    Task<IReadOnlyList<ProjectsReportDto>> GetProjectsAsync(Guid actorUserId, CancellationToken ct = default);
    Task<DirectorReportDto> GetDirectorAsync(Guid actorUserId, CancellationToken ct = default);
    Task<DirectorPulseDto> GetPulseAsync(Guid actorUserId, CancellationToken ct = default);
}
