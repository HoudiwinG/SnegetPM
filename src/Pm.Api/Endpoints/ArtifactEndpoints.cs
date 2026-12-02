using System.Security.Claims;
using Pm.Application.Artifacts;
using Pm.Application.Auth;
using Pm.Application.Common;

namespace Pm.Api.Endpoints;

public static class ArtifactEndpoints
{
    public static IEndpointRouteBuilder MapArtifactEndpoints(this IEndpointRouteBuilder app)
    {
        app.MapPost("/api/tasks/{taskId:guid}/artifacts/upload", async (
            Guid taskId,
            HttpRequest request,
            ClaimsPrincipal user,
            IArtifactService artifacts,
            CancellationToken ct) =>
        {
            try
            {
                var userId = user.GetUserId() ?? throw new AppException("Unauthorized", 401);
                if (!request.HasFormContentType)
                    throw new AppException("Ожидается multipart/form-data.");

                var form = await request.ReadFormAsync(ct);
                var file = form.Files.GetFile("file") ?? form.Files.FirstOrDefault();
                if (file is null || file.Length == 0)
                    throw new AppException("Файл не передан.");

                await using var stream = file.OpenReadStream();
                var created = await artifacts.UploadToTaskAsync(
                    taskId, stream, file.FileName, file.ContentType, userId, ct);
                return Results.Created($"/api/artifacts/{created.Id}/download", created);
            }
            catch (AppException ex)
            {
                return Results.Json(new { error = ex.Message }, statusCode: ex.StatusCode);
            }
        }).RequireAuthorization().DisableAntiforgery();

        app.MapPost("/api/tasks/{taskId:guid}/artifacts", async (
            Guid taskId,
            AttachUrlBody body,
            ClaimsPrincipal user,
            IArtifactService artifacts,
            CancellationToken ct) =>
        {
            try
            {
                var userId = user.GetUserId() ?? throw new AppException("Unauthorized", 401);
                var created = await artifacts.AttachUrlAsync(taskId, body.Url, userId, ct);
                return Results.Created($"/api/tasks/{taskId}/artifacts/{created.Id}", created);
            }
            catch (AppException ex)
            {
                return Results.Json(new { error = ex.Message }, statusCode: ex.StatusCode);
            }
        }).RequireAuthorization();

        app.MapGet("/api/artifacts/{artifactId:guid}/download", async (
            Guid artifactId,
            ClaimsPrincipal user,
            IArtifactService artifacts,
            CancellationToken ct) =>
        {
            try
            {
                var userId = user.GetUserId() ?? throw new AppException("Unauthorized", 401);
                var (stream, fileName, contentType, _) = await artifacts.DownloadAsync(artifactId, userId, ct);
                return Results.File(stream, contentType ?? "application/octet-stream", fileName);
            }
            catch (AppException ex)
            {
                return Results.Json(new { error = ex.Message }, statusCode: ex.StatusCode);
            }
        }).RequireAuthorization();

        return app;
    }
}

public sealed record AttachUrlBody(string Url);
