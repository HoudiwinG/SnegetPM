using Pm.Domain.Enums;

namespace Pm.Application.Reports;

public sealed record SlaPriorityBucketDto(
    string Priority,
    int TotalClosed,
    int OnTimeClosed,
    double OnTimePercent,
    int OverdueOpen,
    int CompletedOvertime);

public sealed record SlaDashboardDto(
    Guid? DepartmentId,
    string? DepartmentCode,
    int TotalClosed,
    int OnTimeClosed,
    double OnTimePercent,
    int OverdueOpen,
    int CompletedOvertime,
    IReadOnlyList<SlaPriorityBucketDto> ByPriority);

public interface ISlaReportService
{
    Task<SlaDashboardDto> GetDepartmentSlaAsync(Guid departmentId, Guid actorUserId, CancellationToken ct = default);
    Task<SlaDashboardDto> GetOrgSlaAsync(Guid actorUserId, CancellationToken ct = default);
}
