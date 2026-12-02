using System.Security.Claims;
using Pm.Application.Auth;
using Pm.Application.Common;
using Pm.Application.Tasks;

namespace Pm.Api.Endpoints;

public static class TaskEndpoints
{
    public static IEndpointRouteBuilder MapTaskEndpoints(this IEndpointRouteBuilder app)
    {
        var group = app.MapGroup("/api/tasks").RequireAuthorization();

        group.MapGet("/{taskId:guid}", async (Guid taskId, ClaimsPrincipal user, ITaskService tasks, CancellationToken ct) =>
        {
            try
            {
                var id = user.GetUserId() ?? throw new AppException("Unauthorized", 401);
                return Results.Ok(await tasks.GetAsync(taskId, id, ct));
            }
            catch (AppException ex) { return Results.Json(new { error = ex.Message }, statusCode: ex.StatusCode); }
        });

        group.MapPost("/", async (CreateTaskRequest body, ClaimsPrincipal user, ITaskService tasks, CancellationToken ct) =>
        {
            try
            {
                var id = user.GetUserId() ?? throw new AppException("Unauthorized", 401);
                var created = await tasks.CreateByHeadOrPmAsync(body, id, ct);
                return Results.Created($"/api/tasks/{created.Id}", created);
            }
            catch (AppException ex) { return Results.Json(new { error = ex.Message }, statusCode: ex.StatusCode); }
        });

        group.MapPost("/department-request", async (DepartmentRequestDto body, ClaimsPrincipal user, ITaskService tasks, CancellationToken ct) =>
        {
            try
            {
                var id = user.GetUserId() ?? throw new AppException("Unauthorized", 401);
                var created = await tasks.CreateDepartmentRequestAsync(body, id, ct);
                return Results.Created($"/api/tasks/{created.Id}", created);
            }
            catch (AppException ex) { return Results.Json(new { error = ex.Message }, statusCode: ex.StatusCode); }
        });

        group.MapPost("/{taskId:guid}/subtasks", async (Guid taskId, CreateSubtaskRequest body, ClaimsPrincipal user, ITaskService tasks, CancellationToken ct) =>
        {
            try
            {
                var id = user.GetUserId() ?? throw new AppException("Unauthorized", 401);
                var created = await tasks.CreateSubtaskAsync(taskId, body, id, ct);
                return Results.Created($"/api/tasks/{created.Id}", created);
            }
            catch (AppException ex) { return Results.Json(new { error = ex.Message }, statusCode: ex.StatusCode); }
        });

        group.MapGet("/{taskId:guid}/subtasks", async (Guid taskId, ClaimsPrincipal user, ITaskService tasks, CancellationToken ct) =>
        {
            try
            {
                var id = user.GetUserId() ?? throw new AppException("Unauthorized", 401);
                return Results.Ok(await tasks.GetSubtasksAsync(taskId, id, ct));
            }
            catch (AppException ex) { return Results.Json(new { error = ex.Message }, statusCode: ex.StatusCode); }
        });

        group.MapPost("/{taskId:guid}/claim", async (Guid taskId, ClaimsPrincipal user, ITaskService tasks, CancellationToken ct) =>
        {
            try
            {
                var id = user.GetUserId() ?? throw new AppException("Unauthorized", 401);
                return Results.Ok(await tasks.ClaimFromBacklogAsync(taskId, id, ct));
            }
            catch (AppException ex) { return Results.Json(new { error = ex.Message }, statusCode: ex.StatusCode); }
        });

        group.MapPost("/{taskId:guid}/assign", async (Guid taskId, AssignTaskRequest body, ClaimsPrincipal user, ITaskService tasks, CancellationToken ct) =>
        {
            try
            {
                var id = user.GetUserId() ?? throw new AppException("Unauthorized", 401);
                return Results.Ok(await tasks.AssignAsync(taskId, body, id, ct));
            }
            catch (AppException ex) { return Results.Json(new { error = ex.Message }, statusCode: ex.StatusCode); }
        });

        group.MapPost("/{taskId:guid}/transition", async (Guid taskId, TransitionTaskRequest body, ClaimsPrincipal user, ITaskService tasks, CancellationToken ct) =>
        {
            try
            {
                var id = user.GetUserId() ?? throw new AppException("Unauthorized", 401);
                return Results.Ok(await tasks.TransitionAsync(taskId, body, id, ct));
            }
            catch (AppException ex) { return Results.Json(new { error = ex.Message }, statusCode: ex.StatusCode); }
        });

        group.MapPost("/{taskId:guid}/close", async (Guid taskId, CloseTaskRequest body, ClaimsPrincipal user, ITaskService tasks, CancellationToken ct) =>
        {
            try
            {
                var id = user.GetUserId() ?? throw new AppException("Unauthorized", 401);
                return Results.Ok(await tasks.CloseAsync(taskId, body, id, ct));
            }
            catch (AppException ex) { return Results.Json(new { error = ex.Message }, statusCode: ex.StatusCode); }
        });

        group.MapPatch("/{taskId:guid}/schedule", async (Guid taskId, UpdateTaskScheduleRequest body, ClaimsPrincipal user, ITaskService tasks, CancellationToken ct) =>
        {
            try
            {
                var id = user.GetUserId() ?? throw new AppException("Unauthorized", 401);
                return Results.Ok(await tasks.UpdateScheduleAsync(taskId, body, id, ct));
            }
            catch (AppException ex) { return Results.Json(new { error = ex.Message }, statusCode: ex.StatusCode); }
        });

        group.MapPost("/{taskId:guid}/reject", async (Guid taskId, RejectRequestDto body, ClaimsPrincipal user, ITaskService tasks, CancellationToken ct) =>
        {
            try
            {
                var id = user.GetUserId() ?? throw new AppException("Unauthorized", 401);
                return Results.Ok(await tasks.RejectRequestAsync(taskId, body, id, ct));
            }
            catch (AppException ex) { return Results.Json(new { error = ex.Message }, statusCode: ex.StatusCode); }
        });

        app.MapGet("/api/me/requests", async (ClaimsPrincipal user, ITaskService tasks, CancellationToken ct) =>
        {
            try
            {
                var id = user.GetUserId() ?? throw new AppException("Unauthorized", 401);
                return Results.Ok(await tasks.GetMyRequestsAsync(id, ct));
            }
            catch (AppException ex) { return Results.Json(new { error = ex.Message }, statusCode: ex.StatusCode); }
        }).RequireAuthorization();

        return app;
    }
}
