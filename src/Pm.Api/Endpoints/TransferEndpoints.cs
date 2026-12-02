using System.Security.Claims;
using Pm.Application.Auth;
using Pm.Application.Common;
using Pm.Application.Transfers;

namespace Pm.Api.Endpoints;

public static class TransferEndpoints
{
    public static IEndpointRouteBuilder MapTransferEndpoints(this IEndpointRouteBuilder app)
    {
        app.MapPost("/api/tasks/{taskId:guid}/transfer", async (
            Guid taskId, CreateTransferRequest body, ClaimsPrincipal user, ITransferService transfers, CancellationToken ct) =>
        {
            try
            {
                var id = user.GetUserId() ?? throw new AppException("Unauthorized", 401);
                var created = await transfers.RequestAsync(taskId, body, id, ct);
                return Results.Created($"/api/transfers/{created.Id}", created);
            }
            catch (AppException ex) { return Results.Json(new { error = ex.Message }, statusCode: ex.StatusCode); }
        }).RequireAuthorization();

        app.MapPost("/api/transfers/{transferId:guid}/approve-source", async (
            Guid transferId, ClaimsPrincipal user, ITransferService transfers, CancellationToken ct) =>
        {
            try
            {
                var id = user.GetUserId() ?? throw new AppException("Unauthorized", 401);
                return Results.Ok(await transfers.ApproveSourceAsync(transferId, id, ct));
            }
            catch (AppException ex) { return Results.Json(new { error = ex.Message }, statusCode: ex.StatusCode); }
        }).RequireAuthorization();

        app.MapPost("/api/transfers/{transferId:guid}/reject-source", async (
            Guid transferId, ReviewTransferRequest body, ClaimsPrincipal user, ITransferService transfers, CancellationToken ct) =>
        {
            try
            {
                var id = user.GetUserId() ?? throw new AppException("Unauthorized", 401);
                return Results.Ok(await transfers.RejectSourceAsync(transferId, body, id, ct));
            }
            catch (AppException ex) { return Results.Json(new { error = ex.Message }, statusCode: ex.StatusCode); }
        }).RequireAuthorization();

        app.MapPost("/api/transfers/{transferId:guid}/approve-target", async (
            Guid transferId, ClaimsPrincipal user, ITransferService transfers, CancellationToken ct) =>
        {
            try
            {
                var id = user.GetUserId() ?? throw new AppException("Unauthorized", 401);
                return Results.Ok(await transfers.ApproveTargetAsync(transferId, id, ct));
            }
            catch (AppException ex) { return Results.Json(new { error = ex.Message }, statusCode: ex.StatusCode); }
        }).RequireAuthorization();

        app.MapPost("/api/transfers/{transferId:guid}/reject-target", async (
            Guid transferId, ReviewTransferRequest body, ClaimsPrincipal user, ITransferService transfers, CancellationToken ct) =>
        {
            try
            {
                var id = user.GetUserId() ?? throw new AppException("Unauthorized", 401);
                return Results.Ok(await transfers.RejectTargetAsync(transferId, body, id, ct));
            }
            catch (AppException ex) { return Results.Json(new { error = ex.Message }, statusCode: ex.StatusCode); }
        }).RequireAuthorization();

        app.MapGet("/api/transfers/queue", async (ClaimsPrincipal user, ITransferService transfers, CancellationToken ct) =>
        {
            try
            {
                var id = user.GetUserId() ?? throw new AppException("Unauthorized", 401);
                return Results.Ok(await transfers.GetQueueAsync(id, ct));
            }
            catch (AppException ex) { return Results.Json(new { error = ex.Message }, statusCode: ex.StatusCode); }
        }).RequireAuthorization();

        app.MapGet("/api/tasks/{taskId:guid}/timeline", async (
            Guid taskId, ClaimsPrincipal user, ITimelineService timeline, CancellationToken ct) =>
        {
            try
            {
                var id = user.GetUserId() ?? throw new AppException("Unauthorized", 401);
                return Results.Ok(await timeline.GetTimelineAsync(taskId, id, ct));
            }
            catch (AppException ex) { return Results.Json(new { error = ex.Message }, statusCode: ex.StatusCode); }
        }).RequireAuthorization();

        return app;
    }
}
