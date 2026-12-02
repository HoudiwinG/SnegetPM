namespace Pm.Application.Projects;

public sealed record ProjectTemplateNodeDto(
    Guid Id,
    Guid? ParentNodeId,
    string Title,
    string Purpose,
    string DoneCriteria,
    int SortOrder,
    string? DefaultDepartmentCode);

public sealed record ProjectTemplateDto(
    Guid Id,
    string Code,
    string Name,
    string? Description,
    bool IsActive,
    IReadOnlyList<ProjectTemplateNodeDto> Nodes);

public sealed record CreateProjectFromTemplateRequest(
    string? Title = null,
    string? Description = null,
    Guid? PortfolioId = null,
    DateTime? StartAt = null,
    DateTime? DueAt = null,
    string? DefaultDepartmentCode = null);

public interface IProjectTemplateService
{
    Task<IReadOnlyList<ProjectTemplateDto>> ListTemplatesAsync(Guid actorUserId, CancellationToken ct = default);
    Task<ProjectDto> CreateProjectFromTemplateAsync(
        Guid templateId,
        CreateProjectFromTemplateRequest request,
        Guid actorUserId,
        CancellationToken ct = default);
}
