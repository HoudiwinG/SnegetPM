namespace Pm.Application.Search;

public sealed record SearchHitDto(
    string Kind,
    Guid Id,
    string Title,
    string? Subtitle,
    Guid? ProjectId,
    Guid? DepartmentId,
    string? Status);

public sealed record SearchResultDto(
    string Query,
    IReadOnlyList<SearchHitDto> Hits);

public interface ISearchService
{
    Task<SearchResultDto> SearchAsync(string? query, int limit, Guid actorUserId, CancellationToken ct = default);
}
