using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;
using Pm.Domain.Enums;
using Pm.Infrastructure.Persistence;
using Pm.Infrastructure.Storage;

namespace Pm.Infrastructure.Jobs;

/// <summary>Ежедневный retention: 6 мес → архив, +2 года → удаление файла.</summary>
public sealed class ArtifactRetentionService(
    IServiceScopeFactory scopeFactory,
    IOptions<ArtifactStorageOptions> options,
    ILogger<ArtifactRetentionService> logger) : BackgroundService
{
    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        // first run after short delay, then every 24h
        try { await Task.Delay(TimeSpan.FromSeconds(20), stoppingToken); }
        catch (OperationCanceledException) { return; }

        while (!stoppingToken.IsCancellationRequested)
        {
            try
            {
                await RunOnceAsync(stoppingToken);
            }
            catch (Exception ex) when (ex is not OperationCanceledException)
            {
                logger.LogError(ex, "Artifact retention failed");
            }

            try { await Task.Delay(TimeSpan.FromHours(24), stoppingToken); }
            catch (OperationCanceledException) { break; }
        }
    }

    public async Task RunOnceAsync(CancellationToken ct = default)
    {
        await using var scope = scopeFactory.CreateAsyncScope();
        var db = scope.ServiceProvider.GetRequiredService<AppDbContext>();
        var storage = scope.ServiceProvider.GetRequiredService<IFileStorage>();
        await storage.EnsureReadyAsync(ct);

        var now = DateTime.UtcNow;
        var archiveAfter = now.AddMonths(-6);
        var deleteAfter = now.AddMonths(-30); // 6m active + 24m archive

        var toArchive = await db.Artifacts
            .Where(a => a.Kind == ArtifactKind.File
                        && a.StorageState == ArtifactStorageState.Active
                        && a.UploadedAt <= archiveAfter
                        && a.StorageKey != null)
            .ToListAsync(ct);

        var archived = 0;
        foreach (var a in toArchive)
        {
            if (MoveFile(a.StorageKey!, ArtifactLocation.Active, ArtifactLocation.Archive, options.Value))
            {
                a.StorageState = ArtifactStorageState.Archived;
                a.ArchivedAt = now;
                archived++;
            }
        }

        var toDelete = await db.Artifacts
            .Where(a => a.Kind == ArtifactKind.File
                        && a.StorageState == ArtifactStorageState.Archived
                        && (a.ArchivedAt ?? a.UploadedAt) <= deleteAfter
                        && a.StorageKey != null)
            .ToListAsync(ct);

        var deleted = 0;
        foreach (var a in toDelete)
        {
            DeleteFile(a.StorageKey!, ArtifactLocation.Archive, options.Value);
            a.StorageState = ArtifactStorageState.Deleted;
            a.DeletedAt = now;
            deleted++;
        }

        if (archived + deleted > 0)
            await db.SaveChangesAsync(ct);

        logger.LogInformation("Artifact retention: archived={Archived}, deleted={Deleted}", archived, deleted);
    }

    private static bool MoveFile(string key, ArtifactLocation from, ArtifactLocation to, ArtifactStorageOptions opts)
    {
        var srcRoot = from == ArtifactLocation.Archive ? opts.ArchivePath : opts.RootPath;
        var dstRoot = to == ArtifactLocation.Archive ? opts.ArchivePath : opts.RootPath;
        var src = Path.Combine(srcRoot, key.Replace('/', Path.DirectorySeparatorChar));
        var dst = Path.Combine(dstRoot, key.Replace('/', Path.DirectorySeparatorChar));
        if (!File.Exists(src))
            return false;
        Directory.CreateDirectory(Path.GetDirectoryName(dst)!);
        File.Move(src, dst, overwrite: true);
        return true;
    }

    private static void DeleteFile(string key, ArtifactLocation location, ArtifactStorageOptions opts)
    {
        var root = location == ArtifactLocation.Archive ? opts.ArchivePath : opts.RootPath;
        var path = Path.Combine(root, key.Replace('/', Path.DirectorySeparatorChar));
        if (File.Exists(path))
            File.Delete(path);
    }
}
