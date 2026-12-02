using Pm.Application.Tasks;

namespace Pm.Application.Artifacts;

public sealed record UploadArtifactResult(ArtifactDto Artifact);

public interface IArtifactService
{
    Task<ArtifactDto> UploadToTaskAsync(Guid taskId, Stream content, string fileName, string? contentType, Guid actorUserId, CancellationToken ct = default);
    Task<ArtifactDto> AttachUrlAsync(Guid taskId, string url, Guid actorUserId, CancellationToken ct = default);
    Task<(Stream Stream, string FileName, string? ContentType, ArtifactStorageStateHint State)> DownloadAsync(Guid artifactId, Guid actorUserId, CancellationToken ct = default);
}

public enum ArtifactStorageStateHint
{
    Active = 0,
    Archived = 1,
    Deleted = 2
}
