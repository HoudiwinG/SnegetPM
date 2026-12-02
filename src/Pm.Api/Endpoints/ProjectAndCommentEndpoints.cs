using System.Security.Claims;
using Pm.Application.Auth;
using Pm.Application.Comments;
using Pm.Application.Common;
using Pm.Application.Projects;
using Pm.Application.Search;

namespace Pm.Api.Endpoints;

public static class ProjectAndCommentEndpoints
{
    public static IEndpointRouteBuilder MapProjectAndCommentEndpoints(this IEndpointRouteBuilder app)
    {
        app.MapGet("/api/project-templates", async (ClaimsPrincipal user, IProjectTemplateService templates, CancellationToken ct) =>
        {
            try
            {
                var id = user.GetUserId() ?? throw new AppException("Unauthorized", 401);
                return Results.Ok(await templates.ListTemplatesAsync(id, ct));
            }
            catch (AppException ex) { return Results.Json(new { error = ex.Message }, statusCode: ex.StatusCode); }
        }).RequireAuthorization();

        app.MapGet("/api/search", async (
            string? q,
            int? limit,
            ClaimsPrincipal user,
            ISearchService search,
            CancellationToken ct) =>
        {
            try
            {
                var id = user.GetUserId() ?? throw new AppException("Unauthorized", 401);
                return Results.Ok(await search.SearchAsync(q, limit ?? 20, id, ct));
            }
            catch (AppException ex) { return Results.Json(new { error = ex.Message }, statusCode: ex.StatusCode); }
        }).RequireAuthorization();

        var projects = app.MapGroup("/api/projects").RequireAuthorization();

        projects.MapGet("/", async (ClaimsPrincipal user, IProjectService svc, CancellationToken ct) =>
        {
            try
            {
                var id = user.GetUserId() ?? throw new AppException("Unauthorized", 401);
                return Results.Ok(await svc.ListAsync(id, ct));
            }
            catch (AppException ex) { return Results.Json(new { error = ex.Message }, statusCode: ex.StatusCode); }
        });

        projects.MapPost("/", async (CreateProjectRequest body, ClaimsPrincipal user, IProjectService svc, CancellationToken ct) =>
        {
            try
            {
                var id = user.GetUserId() ?? throw new AppException("Unauthorized", 401);
                var created = await svc.CreateAsync(body, id, ct);
                return Results.Created($"/api/projects/{created.Id}", created);
            }
            catch (AppException ex) { return Results.Json(new { error = ex.Message }, statusCode: ex.StatusCode); }
        });

        projects.MapPost("/from-template/{templateId:guid}", async (
            Guid templateId,
            CreateProjectFromTemplateRequest? body,
            ClaimsPrincipal user,
            IProjectTemplateService templates,
            CancellationToken ct) =>
        {
            try
            {
                var id = user.GetUserId() ?? throw new AppException("Unauthorized", 401);
                var created = await templates.CreateProjectFromTemplateAsync(
                    templateId,
                    body ?? new CreateProjectFromTemplateRequest(),
                    id,
                    ct);
                return Results.Created($"/api/projects/{created.Id}", created);
            }
            catch (AppException ex) { return Results.Json(new { error = ex.Message }, statusCode: ex.StatusCode); }
        });

        projects.MapGet("/{projectId:guid}", async (Guid projectId, ClaimsPrincipal user, IProjectService svc, CancellationToken ct) =>
        {
            try
            {
                var id = user.GetUserId() ?? throw new AppException("Unauthorized", 401);
                return Results.Ok(await svc.GetAsync(projectId, id, ct));
            }
            catch (AppException ex) { return Results.Json(new { error = ex.Message }, statusCode: ex.StatusCode); }
        });

        projects.MapGet("/{projectId:guid}/erp-link", async (Guid projectId, ClaimsPrincipal user, IProjectService svc, CancellationToken ct) =>
        {
            try
            {
                var id = user.GetUserId() ?? throw new AppException("Unauthorized", 401);
                return Results.Ok(await svc.GetErpLinkAsync(projectId, id, ct));
            }
            catch (AppException ex) { return Results.Json(new { error = ex.Message }, statusCode: ex.StatusCode); }
        });

        projects.MapGet("/{projectId:guid}/plan", async (Guid projectId, ClaimsPrincipal user, IProjectService svc, CancellationToken ct) =>
        {
            try
            {
                var id = user.GetUserId() ?? throw new AppException("Unauthorized", 401);
                return Results.Ok(await svc.GetPlanAsync(projectId, id, ct));
            }
            catch (AppException ex) { return Results.Json(new { error = ex.Message }, statusCode: ex.StatusCode); }
        });

        projects.MapPost("/{projectId:guid}/dependencies", async (
            Guid projectId, CreateTaskDependencyRequest body, ClaimsPrincipal user, IProjectService svc, CancellationToken ct) =>
        {
            try
            {
                var id = user.GetUserId() ?? throw new AppException("Unauthorized", 401);
                var created = await svc.AddDependencyAsync(projectId, body, id, ct);
                return Results.Created($"/api/projects/{projectId}/dependencies/{created.Id}", created);
            }
            catch (AppException ex) { return Results.Json(new { error = ex.Message }, statusCode: ex.StatusCode); }
        });

        projects.MapDelete("/{projectId:guid}/dependencies/{dependencyId:guid}", async (
            Guid projectId, Guid dependencyId, ClaimsPrincipal user, IProjectService svc, CancellationToken ct) =>
        {
            try
            {
                var id = user.GetUserId() ?? throw new AppException("Unauthorized", 401);
                await svc.DeleteDependencyAsync(projectId, dependencyId, id, ct);
                return Results.NoContent();
            }
            catch (AppException ex) { return Results.Json(new { error = ex.Message }, statusCode: ex.StatusCode); }
        });

        projects.MapPost("/{projectId:guid}/invite", async (Guid projectId, InviteDepartmentRequest body, ClaimsPrincipal user, IProjectService svc, CancellationToken ct) =>
        {
            try
            {
                var id = user.GetUserId() ?? throw new AppException("Unauthorized", 401);
                return Results.Ok(await svc.InviteDepartmentAsync(projectId, body, id, ct));
            }
            catch (AppException ex) { return Results.Json(new { error = ex.Message }, statusCode: ex.StatusCode); }
        });

        projects.MapPost("/{projectId:guid}/departments/{departmentId:guid}/accept", async (Guid projectId, Guid departmentId, ClaimsPrincipal user, IProjectService svc, CancellationToken ct) =>
        {
            try
            {
                var id = user.GetUserId() ?? throw new AppException("Unauthorized", 401);
                return Results.Ok(await svc.AcceptInviteAsync(projectId, departmentId, id, ct));
            }
            catch (AppException ex) { return Results.Json(new { error = ex.Message }, statusCode: ex.StatusCode); }
        });

        projects.MapPost("/{projectId:guid}/departments/{departmentId:guid}/reject-invite", async (Guid projectId, Guid departmentId, ClaimsPrincipal user, IProjectService svc, CancellationToken ct) =>
        {
            try
            {
                var id = user.GetUserId() ?? throw new AppException("Unauthorized", 401);
                return Results.Ok(await svc.RejectInviteAsync(projectId, departmentId, id, ct));
            }
            catch (AppException ex) { return Results.Json(new { error = ex.Message }, statusCode: ex.StatusCode); }
        });

        projects.MapPost("/{projectId:guid}/departments/{departmentId:guid}/request-join", async (Guid projectId, Guid departmentId, ClaimsPrincipal user, IProjectService svc, CancellationToken ct) =>
        {
            try
            {
                var id = user.GetUserId() ?? throw new AppException("Unauthorized", 401);
                return Results.Ok(await svc.RequestJoinAsync(projectId, departmentId, id, ct));
            }
            catch (AppException ex) { return Results.Json(new { error = ex.Message }, statusCode: ex.StatusCode); }
        });

        projects.MapPost("/{projectId:guid}/departments/{departmentId:guid}/approve-join", async (Guid projectId, Guid departmentId, ClaimsPrincipal user, IProjectService svc, CancellationToken ct) =>
        {
            try
            {
                var id = user.GetUserId() ?? throw new AppException("Unauthorized", 401);
                return Results.Ok(await svc.ApproveJoinAsync(projectId, departmentId, id, ct));
            }
            catch (AppException ex) { return Results.Json(new { error = ex.Message }, statusCode: ex.StatusCode); }
        });

        projects.MapPost("/{projectId:guid}/departments/{departmentId:guid}/reject-join", async (Guid projectId, Guid departmentId, ClaimsPrincipal user, IProjectService svc, CancellationToken ct) =>
        {
            try
            {
                var id = user.GetUserId() ?? throw new AppException("Unauthorized", 401);
                return Results.Ok(await svc.RejectJoinAsync(projectId, departmentId, id, ct));
            }
            catch (AppException ex) { return Results.Json(new { error = ex.Message }, statusCode: ex.StatusCode); }
        });

        projects.MapPatch("/{projectId:guid}/meta", async (Guid projectId, UpdateProjectMetaRequest body, ClaimsPrincipal user, IProjectService svc, CancellationToken ct) =>
        {
            try
            {
                var id = user.GetUserId() ?? throw new AppException("Unauthorized", 401);
                return Results.Ok(await svc.UpdateMetaAsync(projectId, body, id, ct));
            }
            catch (AppException ex) { return Results.Json(new { error = ex.Message }, statusCode: ex.StatusCode); }
        });

        projects.MapDelete("/{projectId:guid}", async (Guid projectId, ClaimsPrincipal user, IProjectService svc, CancellationToken ct) =>
        {
            try
            {
                var id = user.GetUserId() ?? throw new AppException("Unauthorized", 401);
                await svc.DeleteAsync(projectId, id, ct);
                return Results.NoContent();
            }
            catch (AppException ex) { return Results.Json(new { error = ex.Message }, statusCode: ex.StatusCode); }
        });

        projects.MapPost("/{projectId:guid}/files", async (
            Guid projectId,
            HttpRequest request,
            ClaimsPrincipal user,
            IProjectService svc,
            CancellationToken ct) =>
        {
            try
            {
                var id = user.GetUserId() ?? throw new AppException("Unauthorized", 401);
                if (!request.HasFormContentType)
                    throw new AppException("Ожидается multipart/form-data.");

                var form = await request.ReadFormAsync(ct);
                var file = form.Files.GetFile("file") ?? form.Files.FirstOrDefault();
                if (file is null || file.Length == 0)
                    throw new AppException("Файл не передан.");

                await using var stream = file.OpenReadStream();
                var created = await svc.UploadFileAsync(projectId, stream, file.FileName, file.ContentType, id, ct);
                return Results.Created($"/api/projects/{projectId}/files/{created.Id}/download", created);
            }
            catch (AppException ex) { return Results.Json(new { error = ex.Message }, statusCode: ex.StatusCode); }
        }).DisableAntiforgery();

        projects.MapGet("/{projectId:guid}/files/{fileId:guid}/download", async (
            Guid projectId,
            Guid fileId,
            ClaimsPrincipal user,
            IProjectService svc,
            CancellationToken ct) =>
        {
            try
            {
                var id = user.GetUserId() ?? throw new AppException("Unauthorized", 401);
                var (stream, fileName, contentType) = await svc.DownloadFileAsync(projectId, fileId, id, ct);
                return Results.File(stream, contentType ?? "application/octet-stream", fileName);
            }
            catch (AppException ex) { return Results.Json(new { error = ex.Message }, statusCode: ex.StatusCode); }
        });

        projects.MapDelete("/{projectId:guid}/files/{fileId:guid}", async (
            Guid projectId,
            Guid fileId,
            ClaimsPrincipal user,
            IProjectService svc,
            CancellationToken ct) =>
        {
            try
            {
                var id = user.GetUserId() ?? throw new AppException("Unauthorized", 401);
                await svc.DeleteFileAsync(projectId, fileId, id, ct);
                return Results.NoContent();
            }
            catch (AppException ex) { return Results.Json(new { error = ex.Message }, statusCode: ex.StatusCode); }
        });

        app.MapGet("/api/tasks/{taskId:guid}/comments", async (Guid taskId, ClaimsPrincipal user, ICommentService svc, CancellationToken ct) =>
        {
            try
            {
                var id = user.GetUserId() ?? throw new AppException("Unauthorized", 401);
                return Results.Ok(await svc.ListAsync(taskId, id, ct));
            }
            catch (AppException ex) { return Results.Json(new { error = ex.Message }, statusCode: ex.StatusCode); }
        }).RequireAuthorization();

        app.MapPost("/api/tasks/{taskId:guid}/comments", async (Guid taskId, CreateCommentRequest body, ClaimsPrincipal user, ICommentService svc, CancellationToken ct) =>
        {
            try
            {
                var id = user.GetUserId() ?? throw new AppException("Unauthorized", 401);
                var created = await svc.AddAsync(taskId, body, id, ct);
                return Results.Created($"/api/tasks/{taskId}/comments/{created.Id}", created);
            }
            catch (AppException ex) { return Results.Json(new { error = ex.Message }, statusCode: ex.StatusCode); }
        }).RequireAuthorization();

        app.MapGet("/api/notifications", async (ClaimsPrincipal user, INotificationService svc, bool? unreadOnly, CancellationToken ct) =>
        {
            try
            {
                var id = user.GetUserId() ?? throw new AppException("Unauthorized", 401);
                return Results.Ok(await svc.ListMineAsync(id, unreadOnly == true, ct));
            }
            catch (AppException ex) { return Results.Json(new { error = ex.Message }, statusCode: ex.StatusCode); }
        }).RequireAuthorization();

        app.MapPost("/api/notifications/{notificationId:guid}/read", async (Guid notificationId, ClaimsPrincipal user, INotificationService svc, CancellationToken ct) =>
        {
            try
            {
                var id = user.GetUserId() ?? throw new AppException("Unauthorized", 401);
                await svc.MarkReadAsync(notificationId, id, ct);
                return Results.NoContent();
            }
            catch (AppException ex) { return Results.Json(new { error = ex.Message }, statusCode: ex.StatusCode); }
        }).RequireAuthorization();

        return app;
    }
}
