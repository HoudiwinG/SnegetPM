namespace Pm.Application.Reports;

public sealed record ResourceLoadDayDto(DateOnly Date, int OpenTaskCount);

public sealed record ResourceLoadAssigneeDto(
    Guid UserId,
    string Login,
    string DisplayName,
    IReadOnlyList<ResourceLoadDayDto> Days);

public sealed record ResourceLoadDto(
    Guid DepartmentId,
    string DepartmentCode,
    DateOnly From,
    DateOnly To,
    IReadOnlyList<ResourceLoadAssigneeDto> Assignees);

public interface IResourceLoadService
{
    Task<ResourceLoadDto> GetDepartmentResourceLoadAsync(
        Guid departmentId,
        DateOnly from,
        DateOnly to,
        Guid actorUserId,
        CancellationToken ct = default);
}
