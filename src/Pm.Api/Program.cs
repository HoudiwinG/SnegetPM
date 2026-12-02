using System.Net;
using System.Net.Sockets;
using System.Threading.RateLimiting;
using System.Text.Json.Serialization;
using System.Security.Claims;
using Microsoft.AspNetCore.Http.Features;
using Microsoft.AspNetCore.RateLimiting;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Options;
using Pm.Api.Endpoints;
using Pm.Application;
using Pm.Application.Audit;
using Pm.Application.Auth;
using Pm.Application.Common;
using Pm.Application.Visibility;
using Pm.Infrastructure;
using Pm.Infrastructure.Auth;
using Pm.Infrastructure.Notifications;
using Pm.Infrastructure.Persistence;
using Pm.Infrastructure.Storage;
using Pm.Domain.Enums;

// Load repo-root .env into process env (does not override existing vars / Compose).
EnvFileLoader.LoadIfPresent();

var builder = WebApplication.CreateBuilder(args);

const long MaxRequestBytes = 22 * 1024 * 1024; // slightly above 20MB app limit so LocalFileStorage returns a clear 413
builder.WebHost.ConfigureKestrel(options =>
{
    options.Limits.MaxRequestBodySize = MaxRequestBytes;
});
builder.Services.Configure<FormOptions>(options =>
{
    options.MultipartBodyLengthLimit = MaxRequestBytes;
});

builder.Services.ConfigureHttpJsonOptions(options =>
{
    options.SerializerOptions.Converters.Add(new JsonStringEnumConverter());
});

builder.Services.AddOpenApi();
builder.Services.AddApplication();
builder.Services.AddInfrastructure(builder.Configuration);

builder.Services.AddRateLimiter(options =>
{
    options.RejectionStatusCode = StatusCodes.Status429TooManyRequests;
    options.AddFixedWindowLimiter("login", opt =>
    {
        opt.PermitLimit = 20;
        opt.Window = TimeSpan.FromMinutes(1);
        opt.QueueLimit = 0;
    });
});

builder.Services.AddCors(options =>
{
    var configured = builder.Configuration.GetSection("Cors:Origins").Get<string[]>()
                     ?? ["http://localhost:5193", "http://localhost:3020"];

    options.AddPolicy("WebClient", policy =>
        policy
            .SetIsOriginAllowed(origin => IsLanOrConfiguredOrigin(origin, configured))
            .AllowAnyHeader()
            .AllowAnyMethod());
});

var app = builder.Build();

await using (var scope = app.Services.CreateAsyncScope())
{
    var storage = scope.ServiceProvider.GetRequiredService<IFileStorage>();
    await storage.EnsureReadyAsync();
}

await DbInitializer.MigrateAndSeedAsync(app.Services);

if (app.Environment.IsDevelopment())
{
    app.MapOpenApi();
}

app.UseCors("WebClient");
app.UseRateLimiter();
app.UseAuthentication();
app.UseAuthorization();

app.MapGet("/api/health", async (
    AppDbContext db,
    IFileStorage storage,
    IOptions<SmtpOptions> smtp,
    IOptions<OidcOptions> oidc,
    CancellationToken ct) =>
{
    var canConnect = await db.Database.CanConnectAsync(ct);
    var users = canConnect ? await db.Users.CountAsync(ct) : 0;
    var departments = canConnect ? await db.Departments.CountAsync(ct) : 0;
    var tasks = canConnect ? await db.Tasks.CountAsync(ct) : 0;
    var audit = canConnect ? await db.AuditEvents.CountAsync(ct) : 0;
    return Results.Ok(new
    {
        status = canConnect ? "Healthy" : "Degraded",
        product = "Sneget Project Management System",
        uiName = "Менеджер задач",
        database = canConnect ? "Connected" : "Unavailable",
        storage = new
        {
            ready = true,
            maxUploadBytes = storage.MaxUploadBytes
        },
        features = new
        {
            oidcEnabled = oidc.Value.Enabled,
            smtpEnabled = smtp.Value.Enabled
        },
        seed = new { users, departments, tasks, audit },
        utc = DateTime.UtcNow
    });
})
.AllowAnonymous();

app.MapGet("/api/health/live", () => Results.Ok(new { status = "Live" })).AllowAnonymous();
app.MapGet("/api/health/ready", async (AppDbContext db, CancellationToken ct) =>
{
    var ok = await db.Database.CanConnectAsync(ct);
    return ok ? Results.Ok(new { status = "Ready" }) : Results.Json(new { status = "NotReady" }, statusCode: 503);
}).AllowAnonymous();

app.MapGet("/api/meta", () => Results.Ok(new
{
    productInternal = "Sneget Project Management System",
    productUi = "Менеджер задач",
    phase = "C",
    stage = 26
}))
.AllowAnonymous();

app.MapGet("/api/auth/oidc/config", (IOidcAuthService oidc) => Results.Ok(oidc.GetConfig()))
.AllowAnonymous();

app.MapPost("/api/auth/oidc/exchange", async (
    OidcExchangeRequest body,
    IOidcAuthService oidc,
    IAuditService audit,
    HttpContext http,
    CancellationToken ct) =>
{
    try
    {
        var result = await oidc.ExchangeAsync(body, ct);
        await audit.WriteAsync(
            "OidcLogin",
            "Auth",
            $"OIDC login {result.User.Login}",
            result.User.Id,
            result.User.Login,
            ipAddress: http.Connection.RemoteIpAddress?.ToString(),
            ct: ct);
        return Results.Ok(result);
    }
    catch (AppException ex)
    {
        return Results.Json(new { error = ex.Message }, statusCode: ex.StatusCode);
    }
})
.AllowAnonymous()
.RequireRateLimiting("login");

app.MapPost("/api/auth/login", async (
    LoginRequest request,
    IAuthService auth,
    IAuditService audit,
    HttpContext http,
    CancellationToken ct) =>
{
    if (string.IsNullOrWhiteSpace(request.Login) || string.IsNullOrWhiteSpace(request.Password))
        return Results.BadRequest(new { error = "Укажите логин и пароль" });

    var result = await auth.LoginAsync(request, ct);
    if (result is null)
    {
        await audit.WriteAsync(
            "LoginFailed",
            "Auth",
            $"Failed login for {request.Login}",
            actorLogin: request.Login,
            ipAddress: http.Connection.RemoteIpAddress?.ToString(),
            ct: ct);
        return Results.Unauthorized();
    }

    await audit.WriteAsync(
        "Login",
        "Auth",
        $"Local login {result.User.Login}",
        result.User.Id,
        result.User.Login,
        ipAddress: http.Connection.RemoteIpAddress?.ToString(),
        ct: ct);
    return Results.Ok(result);
})
.AllowAnonymous()
.RequireRateLimiting("login");

app.MapGet("/api/me", async (ClaimsPrincipal principal, IAuthService auth, CancellationToken ct) =>
{
    var userId = principal.GetUserId();
    if (userId is null) return Results.Unauthorized();
    var me = await auth.GetCurrentUserAsync(userId.Value, ct);
    return me is null ? Results.Unauthorized() : Results.Ok(me);
})
.RequireAuthorization();

app.MapGet("/api/me/departments", async (
    ClaimsPrincipal principal,
    IAuthService auth,
    IVisibilityPolicy visibility,
    AppDbContext db,
    CancellationToken ct) =>
{
    var userId = principal.GetUserId();
    if (userId is null) return Results.Unauthorized();
    var me = await auth.GetCurrentUserAsync(userId.Value, ct);
    if (me is null) return Results.Unauthorized();
    var actor = await auth.GetActorAsync(userId.Value, ct);
    if (actor is null) return Results.Unauthorized();

    // Admin видит все активные отделы (даже без membership).
    if (actor.HasGlobalRole(Pm.Domain.Enums.SystemRole.Admin))
    {
        var all = await db.Departments.AsNoTracking()
            .Where(d => d.IsActive)
            .OrderBy(d => d.Code)
            .Select(d => new { id = d.Id, code = d.Code })
            .ToListAsync(ct);
        return Results.Ok(all);
    }

    return Results.Ok(me.DepartmentIds
        .Zip(me.DepartmentCodes, (id, code) => new { id, code })
        .Where(d => visibility.CanOpenDepartment(d.id, actor))
        .Select(d => new { d.id, d.code })
        .ToList());
})
.RequireAuthorization();

app.MapGet("/api/departments", async (AppDbContext db, CancellationToken ct) =>
{
    var list = await db.Departments.AsNoTracking()
        .Where(d => d.IsActive)
        .OrderBy(d => d.Code)
        .Select(d => new { d.Id, d.Code, d.Name })
        .ToListAsync(ct);
    return Results.Ok(list);
})
.RequireAuthorization();

app.MapGet("/api/departments/{departmentId:guid}/board", async (
    Guid departmentId,
    ClaimsPrincipal principal,
    IAuthService auth,
    IVisibilityPolicy visibility,
    AppDbContext db,
    CancellationToken ct) =>
{
    var userId = principal.GetUserId();
    if (userId is null) return Results.Unauthorized();
    var actor = await auth.GetActorAsync(userId.Value, ct);
    if (actor is null) return Results.Unauthorized();
    if (!visibility.CanOpenDepartment(departmentId, actor))
        return Results.Forbid();

    var tasks = await db.Tasks.AsNoTracking()
        .Include(t => t.Assignee)
        .Include(t => t.Department)
        .Include(t => t.Artifacts)
        .Where(t => t.DepartmentId == departmentId)
        .OrderBy(t => t.CreatedAt)
        .ToListAsync(ct);

    var commentTaskIds = await db.TaskComments.AsNoTracking()
        .Where(c => tasks.Select(t => t.Id).Contains(c.TaskId))
        .Select(c => c.TaskId)
        .Distinct()
        .ToListAsync(ct);
    var commentSet = commentTaskIds.ToHashSet();

    var visible = tasks
        .Where(t => visibility.CanViewTask(t, actor, VisibilityContext.Board))
        .Select(t => new
        {
            t.Id,
            t.Title,
            t.Purpose,
            status = t.Status.ToString(),
            priority = t.Priority.ToString(),
            source = t.Source.ToString(),
            workType = t.WorkType.ToString(),
            assignee = t.Assignee?.Login,
            assigneeDisplayName = t.Assignee?.DisplayName,
            t.AssigneeId,
            t.RequesterUserId,
            t.ProjectId,
            t.ParentTaskId,
            t.DueAt,
            t.CreatedAt,
            t.CompletedOvertime,
            departmentCode = t.Department?.Code,
            hasArtifacts = t.Artifacts.Any(a => a.StorageState != ArtifactStorageState.Deleted),
            hasComments = commentSet.Contains(t.Id)
        })
        .ToList();

    return Results.Ok(new
    {
        departmentId,
        variant = actor.IsHeadOf(departmentId) ? "HeadFullBoard" : "SpecialistC",
        tasks = visible
    });
})
.RequireAuthorization();

app.MapGet("/api/departments/{departmentId:guid}/members", async (
    Guid departmentId,
    ClaimsPrincipal principal,
    IAuthService auth,
    IVisibilityPolicy visibility,
    AppDbContext db,
    CancellationToken ct) =>
{
    var userId = principal.GetUserId();
    if (userId is null) return Results.Unauthorized();
    var actor = await auth.GetActorAsync(userId.Value, ct);
    if (actor is null) return Results.Unauthorized();
    if (!visibility.CanOpenDepartment(departmentId, actor) && !actor.HasGlobalRole(SystemRole.Admin))
        return Results.Forbid();

    var wipRaw = await db.SystemPolicies.AsNoTracking()
        .Where(p => p.Key == "SpecialistWipLimit")
        .Select(p => p.Value)
        .FirstOrDefaultAsync(ct);
    var wipLimit = int.TryParse(wipRaw, out var w) && w > 0 ? w : 8;
    var now = DateTime.UtcNow;

    var memberships = await db.UserDepartments.AsNoTracking()
        .Where(m => m.DepartmentId == departmentId && m.IsActive)
        .Select(m => new
        {
            m.UserId,
            m.User.Login,
            m.User.DisplayName,
            m.IsPrimary,
            Roles = m.User.RoleAssignments
                .Where(r => r.RevokedAt == null && r.ScopeDepartmentId == departmentId)
                .Select(r => r.Role.ToString())
                .ToList()
        })
        .ToListAsync(ct);

    var headUsers = await db.UserRoleAssignments.AsNoTracking()
        .Where(r => r.Role == SystemRole.DepartmentHead
                    && r.ScopeDepartmentId == departmentId
                    && r.RevokedAt == null
                    && r.ValidFrom <= now
                    && (r.ValidTo == null || r.ValidTo >= now)
                    && r.User.IsActive)
        .Select(r => new { r.UserId, r.User.Login, r.User.DisplayName })
        .Distinct()
        .ToListAsync(ct);

    var byId = memberships.ToDictionary(
        m => m.UserId,
        m => (m.UserId, m.Login, m.DisplayName, m.IsPrimary, Roles: (IReadOnlyList<string>)m.Roles));

    foreach (var h in headUsers)
    {
        if (byId.ContainsKey(h.UserId)) continue;
        byId[h.UserId] = (
            h.UserId,
            h.Login,
            h.DisplayName,
            false,
            new[] { SystemRole.DepartmentHead.ToString() });
    }

    var openByUser = await db.Tasks.AsNoTracking()
        .Where(t => t.DepartmentId == departmentId
                    && t.AssigneeId != null
                    && t.Status != WorkTaskStatus.Done
                    && t.Status != WorkTaskStatus.Rejected)
        .GroupBy(t => t.AssigneeId!.Value)
        .Select(g => new { UserId = g.Key, Count = g.Count() })
        .ToDictionaryAsync(x => x.UserId, x => x.Count, ct);

    var members = byId.Values
        .Select(m => new
        {
            userId = m.UserId,
            login = m.Login,
            displayName = m.DisplayName,
            isPrimary = m.IsPrimary,
            roles = m.Roles,
            openTasks = openByUser.GetValueOrDefault(m.UserId),
            wipLimit
        })
        .OrderBy(m => m.displayName)
        .ToList();

    return Results.Ok(members);
})
.RequireAuthorization();

app.MapGet("/api/departments/{departmentId:guid}/resource-load", async (
    Guid departmentId,
    DateOnly? from,
    DateOnly? to,
    ClaimsPrincipal principal,
    Pm.Application.Reports.IResourceLoadService resourceLoad,
    CancellationToken ct) =>
{
    try
    {
        var userId = principal.GetUserId() ?? throw new AppException("Unauthorized", 401);
        var fromDay = from ?? DateOnly.FromDateTime(DateTime.UtcNow.Date);
        var toDay = to ?? fromDay.AddDays(13);
        return Results.Ok(await resourceLoad.GetDepartmentResourceLoadAsync(departmentId, fromDay, toDay, userId, ct));
    }
    catch (AppException ex) { return Results.Json(new { error = ex.Message }, statusCode: ex.StatusCode); }
})
.RequireAuthorization();

app.MapGet("/api/me/my-day", async (
    ClaimsPrincipal principal,
    IAuthService auth,
    IVisibilityPolicy visibility,
    AppDbContext db,
    CancellationToken ct) =>
{
    var userId = principal.GetUserId();
    if (userId is null) return Results.Unauthorized();
    var actor = await auth.GetActorAsync(userId.Value, ct);
    if (actor is null) return Results.Unauthorized();

    var tasks = await db.Tasks.AsNoTracking()
        .Include(t => t.Department)
        .Include(t => t.Assignee)
        .Where(t => t.AssigneeId == userId)
        .OrderBy(t => t.DueAt)
        .ToListAsync(ct);

    return Results.Ok(tasks
        .Where(t => visibility.CanViewTask(t, actor, VisibilityContext.MyDay))
        .Select(t => new
        {
            t.Id,
            t.Title,
            status = t.Status.ToString(),
            priority = t.Priority.ToString(),
            source = t.Source.ToString(),
            workType = t.WorkType.ToString(),
            department = t.Department.Code,
            departmentCode = t.Department.Code,
            assignee = t.Assignee?.Login,
            assigneeDisplayName = t.Assignee?.DisplayName,
            t.AssigneeId,
            t.ParentTaskId,
            t.DueAt,
            t.CreatedAt,
            t.CompletedOvertime
        }));
})
.RequireAuthorization();

app.MapTaskEndpoints();
app.MapArtifactEndpoints();
app.MapTransferEndpoints();
app.MapProjectAndCommentEndpoints();
app.MapReportAndAdminEndpoints();

app.Run();

static bool IsLanOrConfiguredOrigin(string? origin, string[] configured)
{
    if (string.IsNullOrWhiteSpace(origin))
        return false;
    if (configured.Any(o => string.Equals(o, origin, StringComparison.OrdinalIgnoreCase)))
        return true;
    if (!Uri.TryCreate(origin, UriKind.Absolute, out var uri))
        return false;

    var host = uri.Host;
    if (host.Equals("localhost", StringComparison.OrdinalIgnoreCase) || host is "127.0.0.1" or "::1")
        return true;

    if (!IPAddress.TryParse(host, out var ip))
        return false;

    if (ip.AddressFamily != AddressFamily.InterNetwork)
        return false;

    var b = ip.GetAddressBytes();
    // RFC1918 private + link-local
    if (b[0] == 10) return true;
    if (b[0] == 172 && b[1] is >= 16 and <= 31) return true;
    if (b[0] == 192 && b[1] == 168) return true;
    if (b[0] == 169 && b[1] == 254) return true;
    return false;
}

public partial class Program;
