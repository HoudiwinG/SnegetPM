namespace Pm.Application.Reports;

public interface IReportExportService
{
    Task<(byte[] Content, string ContentType, string FileName)> ExportDepartmentAsync(
        Guid departmentId, Guid actorUserId, string format, CancellationToken ct = default);

    Task<(byte[] Content, string ContentType, string FileName)> ExportDirectorAsync(
        Guid actorUserId, string format, CancellationToken ct = default);
}
