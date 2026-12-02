using Microsoft.Extensions.Options;

namespace Pm.Infrastructure.Storage;

public interface IFileStorage
{
    long MaxUploadBytes { get; }
    Task EnsureReadyAsync(CancellationToken ct = default);
    Task<StoredFile> SaveAsync(Stream content, string originalFileName, string? contentType, CancellationToken ct = default);
    Task<(Stream Stream, string? ContentType, string FileName)?> OpenAsync(string storageKey, ArtifactLocation location, CancellationToken ct = default);
    bool Exists(string storageKey, ArtifactLocation location);
}

public enum ArtifactLocation
{
    Active = 0,
    Archive = 1
}

public sealed record StoredFile(
    string StorageKey,
    string FileName,
    string? ContentType,
    long SizeBytes);

public sealed class LocalFileStorage(IOptions<ArtifactStorageOptions> options) : IFileStorage
{
    private readonly ArtifactStorageOptions _options = options.Value;

    public long MaxUploadBytes => _options.MaxUploadBytes;

    public Task EnsureReadyAsync(CancellationToken ct = default)
    {
        Directory.CreateDirectory(_options.RootPath);
        Directory.CreateDirectory(_options.ArchivePath);
        return Task.CompletedTask;
    }

    public async Task<StoredFile> SaveAsync(Stream content, string originalFileName, string? contentType, CancellationToken ct = default)
    {
        await EnsureReadyAsync(ct);

        // Peek length if possible
        if (content.CanSeek && content.Length > _options.MaxUploadBytes)
            throw TooLarge();

        var safeName = Path.GetFileName(originalFileName);
        if (string.IsNullOrWhiteSpace(safeName))
            safeName = "file.bin";

        var key = $"{DateTime.UtcNow:yyyy/MM/dd}/{Guid.NewGuid():N}_{Sanitize(safeName)}";
        var fullPath = Path.Combine(_options.RootPath, key.Replace('/', Path.DirectorySeparatorChar));
        var dir = Path.GetDirectoryName(fullPath)!;
        Directory.CreateDirectory(dir);

        await using var fs = new FileStream(fullPath, FileMode.CreateNew, FileAccess.Write, FileShare.None);
        var buffer = new byte[81920];
        long total = 0;
        int read;
        while ((read = await content.ReadAsync(buffer.AsMemory(0, buffer.Length), ct)) > 0)
        {
            total += read;
            if (total > _options.MaxUploadBytes)
            {
                await fs.DisposeAsync();
                File.Delete(fullPath);
                throw TooLarge();
            }
            await fs.WriteAsync(buffer.AsMemory(0, read), ct);
        }

        return new StoredFile(key, safeName, contentType, total);
    }

    public Task<(Stream Stream, string? ContentType, string FileName)?> OpenAsync(
        string storageKey,
        ArtifactLocation location,
        CancellationToken ct = default)
    {
        var root = location == ArtifactLocation.Archive ? _options.ArchivePath : _options.RootPath;
        var fullPath = Path.Combine(root, storageKey.Replace('/', Path.DirectorySeparatorChar));
        if (!File.Exists(fullPath))
            return Task.FromResult<(Stream, string?, string)?>(null);

        Stream stream = new FileStream(fullPath, FileMode.Open, FileAccess.Read, FileShare.Read);
        var fileName = Path.GetFileName(storageKey);
        return Task.FromResult<(Stream, string?, string)?>((stream, null, fileName));
    }

    public bool Exists(string storageKey, ArtifactLocation location)
    {
        var root = location == ArtifactLocation.Archive ? _options.ArchivePath : _options.RootPath;
        var fullPath = Path.Combine(root, storageKey.Replace('/', Path.DirectorySeparatorChar));
        return File.Exists(fullPath);
    }

    private Application.Common.AppException TooLarge() =>
        new(
            $"Файл больше {_options.MaxUploadBytes / (1024 * 1024)} МБ. Приложите ссылку (URL) вместо файла.",
            413);

    private static string Sanitize(string name)
    {
        foreach (var c in Path.GetInvalidFileNameChars())
            name = name.Replace(c, '_');
        return name.Length > 180 ? name[..180] : name;
    }
}
