using Microsoft.EntityFrameworkCore;
using Pm.Application.Artifacts;
using Pm.Application.Common;
using Pm.Application.Tasks;
using Pm.Application.Auth;
using Pm.Application.Visibility;
using Pm.Domain.Auth;
using Pm.Domain.Entities;
using Pm.Domain.Enums;
using Pm.Infrastructure.Auth;
using Pm.Infrastructure.Persistence;
using Pm.Infrastructure.Storage;

namespace Pm.Infrastructure.Artifacts;

public sealed class ArtifactService(
    AppDbContext db,
    IAuthService auth,
    IVisibilityPolicy visibility,
    IFileStorage storage) : IArtifactService
{
    public async Task<ArtifactDto> UploadToTaskAsync(
        Guid taskId,
        Stream content,
        string fileName,
        string? contentType,
        Guid actorUserId,
        CancellationToken ct = default)
    {
        var actor = await RequireActor(actorUserId, ct);
        var task = await db.Tasks.FirstOrDefaultAsync(t => t.Id == taskId, ct)
                   ?? throw new AppException("Задача не найдена.", 404);
        EnsureCanMutate(task, actor);

        var stored = await storage.SaveAsync(content, fileName, contentType, ct);
        var artifact = new Artifact
        {
            TaskId = taskId,
            Kind = ArtifactKind.File,
            StorageKey = stored.StorageKey,
            FileName = stored.FileName,
            ContentType = stored.ContentType,
            SizeBytes = stored.SizeBytes,
            UploadedByUserId = actorUserId,
            UploadedAt = DateTime.UtcNow,
            StorageState = ArtifactStorageState.Active
        };
        db.Artifacts.Add(artifact);
        db.WorkEvents.Add(new WorkEvent
        {
            TaskId = taskId,
            ActorUserId = actorUserId,
            EventType = "ArtifactUploaded",
            Summary = $"Файл: {stored.FileName} ({stored.SizeBytes} байт)",
            OccurredAt = DateTime.UtcNow
        });
        await db.SaveChangesAsync(ct);
        return Map(artifact);
    }

    public async Task<ArtifactDto> AttachUrlAsync(Guid taskId, string url, Guid actorUserId, CancellationToken ct = default)
    {
        if (string.IsNullOrWhiteSpace(url))
            throw new AppException("URL пуст.");

        var actor = await RequireActor(actorUserId, ct);
        var task = await db.Tasks.FirstOrDefaultAsync(t => t.Id == taskId, ct)
                   ?? throw new AppException("Задача не найдена.", 404);
        EnsureCanMutate(task, actor);

        var artifact = new Artifact
        {
            TaskId = taskId,
            Kind = ArtifactKind.Url,
            Url = url.Trim(),
            UploadedByUserId = actorUserId,
            UploadedAt = DateTime.UtcNow,
            StorageState = ArtifactStorageState.Active
        };
        db.Artifacts.Add(artifact);
        db.WorkEvents.Add(new WorkEvent
        {
            TaskId = taskId,
            ActorUserId = actorUserId,
            EventType = "ArtifactUrlAttached",
            Summary = $"URL: {url.Trim()}",
            OccurredAt = DateTime.UtcNow
        });
        await db.SaveChangesAsync(ct);
        return Map(artifact);
    }

    public async Task<(Stream Stream, string FileName, string? ContentType, ArtifactStorageStateHint State)> DownloadAsync(
        Guid artifactId,
        Guid actorUserId,
        CancellationToken ct = default)
    {
        var actor = await RequireActor(actorUserId, ct);
        var artifact = await db.Artifacts.AsNoTracking()
            .Include(a => a.Task)
            .FirstOrDefaultAsync(a => a.Id == artifactId, ct)
            ?? throw new AppException("Артефакт не найден.", 404);

        EnsureCanView(artifact.Task, actor);

        if (artifact.Kind != ArtifactKind.File)
            throw new AppException("Скачивание доступно только для файловых артефактов.");

        if (artifact.StorageState == ArtifactStorageState.Deleted || string.IsNullOrWhiteSpace(artifact.StorageKey))
            throw new AppException("Файл удалён по политике хранения.", 410);

        var location = artifact.StorageState == ArtifactStorageState.Archived
            ? ArtifactLocation.Archive
            : ArtifactLocation.Active;

        var opened = await storage.OpenAsync(artifact.StorageKey, location, ct);
        if (opened is null)
            throw new AppException("Файл не найден на диске.", 404);

        var (stream, _, _) = opened.Value;
        return (
            stream,
            artifact.FileName ?? Path.GetFileName(artifact.StorageKey),
            artifact.ContentType,
            artifact.StorageState switch
            {
                ArtifactStorageState.Archived => ArtifactStorageStateHint.Archived,
                ArtifactStorageState.Deleted => ArtifactStorageStateHint.Deleted,
                _ => ArtifactStorageStateHint.Active
            });
    }

    private async Task<VisibilityActor> RequireActor(Guid userId, CancellationToken ct) =>
        await auth.GetActorAsync(userId, ct) ?? throw new AppException("Unauthorized", 401);

    private void EnsureCanView(WorkTask task, VisibilityActor actor)
    {
        if (!(visibility.CanViewTask(task, actor)
              || visibility.CanViewTask(task, actor, VisibilityContext.MyDay)
              || visibility.CanViewTask(task, actor, VisibilityContext.MyRequests)
              || actor.IsHeadOf(task.DepartmentId)
              || actor.IsAdmin
              || (AuthorizationGuard.Allows(actor, PermissionKeys.ManageProjects) && task.ProjectId is not null)))
            throw new AppException("Нет доступа к артефакту.", 403);
    }

    private void EnsureCanMutate(WorkTask task, VisibilityActor actor)
    {
        if (actor.IsAdmin || actor.IsHeadOf(task.DepartmentId))
            return;
        if (task.AssigneeId == actor.UserId)
            return;
        if (AuthorizationGuard.Allows(actor, PermissionKeys.MutateTasks, task.DepartmentId))
            return;
        if (AuthorizationGuard.Allows(actor, PermissionKeys.ManageProjects) && task.ProjectId is not null)
            return;
        throw new AppException("Недостаточно прав для загрузки артефакта.", 403);
    }

    private static ArtifactDto Map(Artifact a) => new(
        a.Id,
        a.Kind.ToString(),
        a.Url,
        a.FileName,
        a.StorageState.ToString(),
        a.SizeBytes,
        a.ContentType);
}
