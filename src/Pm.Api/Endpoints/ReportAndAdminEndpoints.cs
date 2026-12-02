using System.Security.Claims;
using Microsoft.EntityFrameworkCore;
using Pm.Application.Auth;
using Pm.Application.Common;
using Pm.Application.Reports;
using Pm.Application.Audit;
using Pm.Application.Webhooks;
using Pm.Domain.Auth;
using Pm.Domain.Entities;
using Pm.Domain.Enums;
using Pm.Infrastructure.Auth;
using Pm.Infrastructure.Persistence;

namespace Pm.Api.Endpoints;

public static class ReportAndAdminEndpoints
{
    public static IEndpointRouteBuilder MapReportAndAdminEndpoints(this IEndpointRouteBuilder app)
    {
        app.MapGet("/api/reports/departments/{departmentId:guid}", async (
            Guid departmentId, ClaimsPrincipal user, IReportService reports, CancellationToken ct) =>
        {
            try
            {
                var id = user.GetUserId() ?? throw new AppException("Unauthorized", 401);
                return Results.Ok(await reports.GetDepartmentAsync(departmentId, id, ct));
            }
            catch (AppException ex) { return Results.Json(new { error = ex.Message }, statusCode: ex.StatusCode); }
        }).RequireAuthorization();

        app.MapGet("/api/reports/projects", async (ClaimsPrincipal user, IReportService reports, CancellationToken ct) =>
        {
            try
            {
                var id = user.GetUserId() ?? throw new AppException("Unauthorized", 401);
                return Results.Ok(await reports.GetProjectsAsync(id, ct));
            }
            catch (AppException ex) { return Results.Json(new { error = ex.Message }, statusCode: ex.StatusCode); }
        }).RequireAuthorization();

        app.MapGet("/api/reports/director", async (ClaimsPrincipal user, IReportService reports, CancellationToken ct) =>
        {
            try
            {
                var id = user.GetUserId() ?? throw new AppException("Unauthorized", 401);
                return Results.Ok(await reports.GetDirectorAsync(id, ct));
            }
            catch (AppException ex) { return Results.Json(new { error = ex.Message }, statusCode: ex.StatusCode); }
        }).RequireAuthorization();

        app.MapGet("/api/reports/pulse", async (ClaimsPrincipal user, IReportService reports, CancellationToken ct) =>
        {
            try
            {
                var id = user.GetUserId() ?? throw new AppException("Unauthorized", 401);
                return Results.Ok(await reports.GetPulseAsync(id, ct));
            }
            catch (AppException ex) { return Results.Json(new { error = ex.Message }, statusCode: ex.StatusCode); }
        }).RequireAuthorization();

        app.MapGet("/api/reports/departments/{departmentId:guid}/export", async (
            Guid departmentId,
            string? format,
            ClaimsPrincipal user,
            IReportExportService export,
            CancellationToken ct) =>
        {
            try
            {
                var id = user.GetUserId() ?? throw new AppException("Unauthorized", 401);
                var (content, contentType, fileName) = await export.ExportDepartmentAsync(departmentId, id, format ?? "xlsx", ct);
                return Results.File(content, contentType, fileName);
            }
            catch (AppException ex) { return Results.Json(new { error = ex.Message }, statusCode: ex.StatusCode); }
        }).RequireAuthorization();

        app.MapGet("/api/reports/director/export", async (
            string? format,
            ClaimsPrincipal user,
            IReportExportService export,
            CancellationToken ct) =>
        {
            try
            {
                var id = user.GetUserId() ?? throw new AppException("Unauthorized", 401);
                var (content, contentType, fileName) = await export.ExportDirectorAsync(id, format ?? "xlsx", ct);
                return Results.File(content, contentType, fileName);
            }
            catch (AppException ex) { return Results.Json(new { error = ex.Message }, statusCode: ex.StatusCode); }
        }).RequireAuthorization();

        app.MapGet("/api/reports/sla/departments/{departmentId:guid}", async (
            Guid departmentId, ClaimsPrincipal user, ISlaReportService sla, CancellationToken ct) =>
        {
            try
            {
                var id = user.GetUserId() ?? throw new AppException("Unauthorized", 401);
                return Results.Ok(await sla.GetDepartmentSlaAsync(departmentId, id, ct));
            }
            catch (AppException ex) { return Results.Json(new { error = ex.Message }, statusCode: ex.StatusCode); }
        }).RequireAuthorization();

        app.MapGet("/api/reports/sla/org", async (ClaimsPrincipal user, ISlaReportService sla, CancellationToken ct) =>
        {
            try
            {
                var id = user.GetUserId() ?? throw new AppException("Unauthorized", 401);
                return Results.Ok(await sla.GetOrgSlaAsync(id, ct));
            }
            catch (AppException ex) { return Results.Json(new { error = ex.Message }, statusCode: ex.StatusCode); }
        }).RequireAuthorization();

        var admin = app.MapGroup("/api/admin").RequireAuthorization();

        admin.MapGet("/webhooks", async (ClaimsPrincipal user, IAuthService auth, IWebhookAdminService webhooks, CancellationToken ct) =>
        {
            try
            {
                await EnsureAdmin(user, auth, ct);
                return Results.Ok(await webhooks.ListAsync(ct));
            }
            catch (AppException ex) { return Results.Json(new { error = ex.Message }, statusCode: ex.StatusCode); }
        });

        admin.MapPost("/webhooks", async (
            CreateWebhookRequest body,
            ClaimsPrincipal user,
            IAuthService auth,
            IWebhookAdminService webhooks,
            CancellationToken ct) =>
        {
            try
            {
                await EnsureAdmin(user, auth, ct);
                var created = await webhooks.CreateAsync(body, ct);
                return Results.Created($"/api/admin/webhooks/{created.Id}", created);
            }
            catch (AppException ex) { return Results.Json(new { error = ex.Message }, statusCode: ex.StatusCode); }
        });

        admin.MapGet("/users", async (ClaimsPrincipal user, IAuthService auth, AppDbContext db, CancellationToken ct) =>
        {
            try
            {
                await EnsureAdmin(user, auth, ct);
                var users = await db.Users.AsNoTracking()
                    .OrderBy(u => u.Login)
                    .Select(u => new
                    {
                        u.Id,
                        u.Login,
                        u.DisplayName,
                        u.Email,
                        u.IsActive,
                        u.CreatedAt,
                        isLocal = PasswordSecurity.IsLocalAccount(u.PasswordHash),
                        departments = u.Departments.Where(m => m.IsActive).Select(m => new { m.DepartmentId, m.Department.Code, m.Department.Name, m.IsPrimary }),
                        roles = u.RoleAssignments.Where(r => r.RevokedAt == null).Select(r => new
                        {
                            r.Id,
                            role = r.Role.ToString(),
                            r.ScopeDepartmentId,
                            scopeCode = r.ScopeDepartment != null ? r.ScopeDepartment.Code : null,
                            r.Basis,
                            r.ValidFrom,
                            r.ValidTo
                        }),
                        openTasks = db.Tasks.Count(t => t.AssigneeId == u.Id && t.Status != WorkTaskStatus.Done && t.Status != WorkTaskStatus.Rejected)
                    }).ToListAsync(ct);
                return Results.Ok(users);
            }
            catch (AppException ex) { return Results.Json(new { error = ex.Message }, statusCode: ex.StatusCode); }
        });

        admin.MapGet("/users/{userId:guid}", async (Guid userId, ClaimsPrincipal user, IAuthService auth, AppDbContext db, CancellationToken ct) =>
        {
            try
            {
                await EnsureAdmin(user, auth, ct);
                var u = await db.Users.AsNoTracking()
                    .Where(x => x.Id == userId)
                    .Select(x => new
                    {
                        x.Id,
                        x.Login,
                        x.DisplayName,
                        x.Email,
                        x.IsActive,
                        x.CreatedAt,
                        isLocal = PasswordSecurity.IsLocalAccount(x.PasswordHash),
                        departments = x.Departments.Select(m => new
                        {
                            m.DepartmentId,
                            m.Department.Code,
                            m.Department.Name,
                            m.IsPrimary,
                            m.IsActive
                        }),
                        roles = x.RoleAssignments.OrderByDescending(r => r.GrantedAt).Select(r => new
                        {
                            r.Id,
                            role = r.Role.ToString(),
                            r.ScopeDepartmentId,
                            scopeCode = r.ScopeDepartment != null ? r.ScopeDepartment.Code : null,
                            r.Basis,
                            r.ValidFrom,
                            r.ValidTo,
                            r.RevokedAt,
                            r.GrantedAt
                        }),
                        openTasks = db.Tasks.Count(t => t.AssigneeId == x.Id && t.Status != WorkTaskStatus.Done && t.Status != WorkTaskStatus.Rejected),
                        completedTasks = db.Tasks.Count(t => t.AssigneeId == x.Id && t.Status == WorkTaskStatus.Done)
                    })
                    .FirstOrDefaultAsync(ct)
                    ?? throw new AppException("Пользователь не найден.", 404);
                return Results.Ok(u);
            }
            catch (AppException ex) { return Results.Json(new { error = ex.Message }, statusCode: ex.StatusCode); }
        });

        admin.MapPost("/users", async (
            AdminUserCreateRequest body,
            ClaimsPrincipal user,
            IAuthService auth,
            AppDbContext db,
            IAuditService audit,
            CancellationToken ct) =>
        {
            try
            {
                _ = await EnsureAdmin(user, auth, ct);
                throw new AppException("Создание локальных учётных записей отключено. Используйте LDAP/OIDC, локально разрешён только admin.");
            }
            catch (AppException ex) { return Results.Json(new { error = ex.Message }, statusCode: ex.StatusCode); }
        });

        admin.MapDelete("/users/{userId:guid}", async (
            Guid userId,
            ClaimsPrincipal user,
            IAuthService auth,
            AppDbContext db,
            IAuditService audit,
            CancellationToken ct) =>
        {
            try
            {
                var adminId = await EnsureAdmin(user, auth, ct);
                if (userId == adminId)
                    throw new AppException("Нельзя удалить собственную учётную запись.");

                var target = await db.Users.FirstOrDefaultAsync(u => u.Id == userId, ct)
                             ?? throw new AppException("Пользователь не найден.", 404);

                if (!PasswordSecurity.IsLocalAccount(target.PasswordHash))
                    throw new AppException("Удалять можно только локальные учётные записи. LDAP-аккаунт можно отключить.");

                var hasHistory =
                    await db.Tasks.AnyAsync(t => t.CreatedByUserId == userId, ct)
                    || await db.Artifacts.AnyAsync(a => a.UploadedByUserId == userId, ct)
                    || await db.Effects.AnyAsync(e => e.RecordedByUserId == userId, ct)
                    || await db.TaskComments.AnyAsync(c => c.AuthorUserId == userId, ct)
                    || await db.TaskTransferRequests.AnyAsync(t => t.InitiatorUserId == userId, ct)
                    || await db.Projects.AnyAsync(p => p.CreatedByUserId == userId, ct);

                if (hasHistory)
                {
                    target.IsActive = false;
                    await db.SaveChangesAsync(ct);
                    await audit.WriteAsync(
                        "UserDeactivate",
                        "Admin",
                        $"Локальная учётная запись {target.Login} отключена (есть связанные данные)",
                        adminId,
                        ct: ct);
                    return Results.Ok(new
                    {
                        target.Id,
                        target.Login,
                        removed = false,
                        deactivated = true,
                        message = "Учётная запись отключена: есть связанные задачи/данные. Полное удаление невозможно."
                    });
                }

                var memberships = await db.UserDepartments.Where(m => m.UserId == userId).ToListAsync(ct);
                db.UserDepartments.RemoveRange(memberships);
                var roles = await db.UserRoleAssignments.Where(r => r.UserId == userId).ToListAsync(ct);
                db.UserRoleAssignments.RemoveRange(roles);
                var accessRoles = await db.UserAccessRoles.Where(r => r.UserId == userId).ToListAsync(ct);
                db.UserAccessRoles.RemoveRange(accessRoles);
                var notifications = await db.Notifications.Where(n => n.UserId == userId).ToListAsync(ct);
                db.Notifications.RemoveRange(notifications);

                var login = target.Login;
                db.Users.Remove(target);
                await db.SaveChangesAsync(ct);
                await audit.WriteAsync("UserDelete", "Admin", $"Удалена локальная учётная запись {login}", adminId, ct: ct);
                return Results.Ok(new { id = userId, login, removed = true, deactivated = false });
            }
            catch (AppException ex) { return Results.Json(new { error = ex.Message }, statusCode: ex.StatusCode); }
        });

        admin.MapPut("/users/{userId:guid}", async (
            Guid userId,
            AdminUserUpdateRequest body,
            ClaimsPrincipal user,
            IAuthService auth,
            AppDbContext db,
            CancellationToken ct) =>
        {
            try
            {
                await EnsureAdmin(user, auth, ct);
                var target = await db.Users.FirstOrDefaultAsync(u => u.Id == userId, ct)
                             ?? throw new AppException("Пользователь не найден.", 404);
                if (body.DisplayName is not null) target.DisplayName = body.DisplayName.Trim();
                if (body.Email is not null) target.Email = body.Email.Trim();
                if (body.IsActive is not null) target.IsActive = body.IsActive.Value;
                await db.SaveChangesAsync(ct);
                return Results.Ok(new { target.Id, target.Login, target.DisplayName, target.Email, target.IsActive });
            }
            catch (AppException ex) { return Results.Json(new { error = ex.Message }, statusCode: ex.StatusCode); }
        });

        admin.MapPost("/users/{userId:guid}/impersonate", async (
            Guid userId,
            ClaimsPrincipal user,
            IAuthService auth,
            AppDbContext db,
            IJwtTokenService jwt,
            IAuditService audit,
            IPermissionResolver permissions,
            CancellationToken ct) =>
        {
            try
            {
                var adminId = await EnsureAdmin(user, auth, ct);
                var actor = await auth.GetActorAsync(adminId, ct);
                if (actor is null || (!actor.IsAdmin && !actor.HasPermission(Pm.Domain.Auth.PermissionKeys.Impersonate)))
                    throw new AppException("Нет права Impersonate.", 403);

                var target = await db.Users
                    .Include(u => u.Departments).ThenInclude(d => d.Department)
                    .Include(u => u.RoleAssignments).ThenInclude(r => r.ScopeDepartment)
                    .FirstOrDefaultAsync(u => u.Id == userId && u.IsActive, ct)
                    ?? throw new AppException("Пользователь не найден или неактивен.", 404);

                if (target.Id == adminId)
                    throw new AppException("Нельзя имперсонировать самого себя.");

                var memberships = target.Departments.Where(m => m.IsActive).ToList();
                var roles = target.RoleAssignments.Where(r => r.IsActiveAt(DateTime.UtcNow)).ToList();
                var (token, expires) = jwt.CreateToken(target, memberships, roles);

                await audit.WriteAsync(
                    "Impersonate",
                    "Auth",
                    $"Admin вошёл как {target.Login}",
                    adminId,
                    detailsJson: $"{{\"targetUserId\":\"{target.Id}\",\"targetLogin\":\"{target.Login}\"}}",
                    ct: ct);

                var resolved = await permissions.ResolveAsync(target.Id, ct);
                var flat = resolved.Global
                    .Concat(resolved.ByDepartment.SelectMany(kv => kv.Value))
                    .Distinct()
                    .OrderBy(x => x)
                    .ToList();

                var dto = new CurrentUserDto(
                    target.Id,
                    target.Login,
                    target.DisplayName,
                    target.Email,
                    memberships.Select(m => m.Department.Code).OrderBy(c => c).ToList(),
                    memberships.Select(m => m.DepartmentId).ToList(),
                    roles.Select(r => new RoleScopeDto(
                        r.Role.ToString(),
                        r.ScopeDepartmentId,
                        r.ScopeDepartment?.Code)).ToList(),
                    flat);

                return Results.Ok(new LoginResponse(token, expires, dto));
            }
            catch (AppException ex) { return Results.Json(new { error = ex.Message }, statusCode: ex.StatusCode); }
        });

        admin.MapGet("/departments", async (ClaimsPrincipal user, IAuthService auth, AppDbContext db, CancellationToken ct) =>
        {
            try
            {
                await EnsureAdmin(user, auth, ct);
                return Results.Ok(await db.Departments.AsNoTracking().OrderBy(d => d.Code)
                    .Select(d => new
                    {
                        d.Id,
                        d.Code,
                        d.Name,
                        d.IsActive,
                        memberCount = d.Members.Count(m => m.IsActive),
                        openTasks = db.Tasks.Count(t => t.DepartmentId == d.Id && t.Status != WorkTaskStatus.Done && t.Status != WorkTaskStatus.Rejected)
                    }).ToListAsync(ct));
            }
            catch (AppException ex) { return Results.Json(new { error = ex.Message }, statusCode: ex.StatusCode); }
        });

        admin.MapGet("/departments/{departmentId:guid}", async (
            Guid departmentId, ClaimsPrincipal user, IAuthService auth, AppDbContext db, CancellationToken ct) =>
        {
            try
            {
                await EnsureAdmin(user, auth, ct);
                var dept = await db.Departments.AsNoTracking()
                    .Where(d => d.Id == departmentId)
                    .Select(d => new { d.Id, d.Code, d.Name, d.IsActive })
                    .FirstOrDefaultAsync(ct)
                    ?? throw new AppException("Отдел не найден.", 404);

                var members = await db.UserDepartments.AsNoTracking()
                    .Where(m => m.DepartmentId == departmentId && m.IsActive)
                    .Select(m => new
                    {
                        m.UserId,
                        m.User.Login,
                        m.User.DisplayName,
                        m.User.Email,
                        m.IsPrimary,
                        roles = m.User.RoleAssignments
                            .Where(r => r.RevokedAt == null && (r.ScopeDepartmentId == null || r.ScopeDepartmentId == departmentId))
                            .Select(r => new
                            {
                                r.Id,
                                role = r.Role.ToString(),
                                r.ScopeDepartmentId,
                                scopeCode = r.ScopeDepartment != null ? r.ScopeDepartment.Code : null
                            }).ToList(),
                        openTasks = db.Tasks.Count(t => t.AssigneeId == m.UserId && t.DepartmentId == departmentId
                            && t.Status != WorkTaskStatus.Done && t.Status != WorkTaskStatus.Rejected)
                    })
                    .OrderBy(m => m.Login)
                    .ToListAsync(ct);

                return Results.Ok(new { department = dept, members });
            }
            catch (AppException ex) { return Results.Json(new { error = ex.Message }, statusCode: ex.StatusCode); }
        });

        admin.MapPost("/departments", async (
            AdminDepartmentRequest body, ClaimsPrincipal user, IAuthService auth, AppDbContext db, IAuditService audit, CancellationToken ct) =>
        {
            try
            {
                var adminId = await EnsureAdmin(user, auth, ct);
                var code = (body.Code ?? "").Trim().ToUpperInvariant();
                var name = (body.Name ?? "").Trim();
                if (string.IsNullOrWhiteSpace(code) || string.IsNullOrWhiteSpace(name))
                    throw new AppException("Укажите code и name отдела.");
                if (await db.Departments.AnyAsync(d => d.Code == code, ct))
                    throw new AppException($"Отдел с кодом {code} уже существует.");

                var dept = new Department { Code = code, Name = name, IsActive = true };
                db.Departments.Add(dept);
                await db.SaveChangesAsync(ct);
                await audit.WriteAsync("DepartmentCreate", "Admin", $"Создан отдел {code}", adminId, ct: ct);
                return Results.Ok(new { dept.Id, dept.Code, dept.Name, dept.IsActive });
            }
            catch (AppException ex) { return Results.Json(new { error = ex.Message }, statusCode: ex.StatusCode); }
        });

        admin.MapPut("/departments/{departmentId:guid}", async (
            Guid departmentId,
            AdminDepartmentRequest body,
            ClaimsPrincipal user,
            IAuthService auth,
            AppDbContext db,
            IAuditService audit,
            CancellationToken ct) =>
        {
            try
            {
                var adminId = await EnsureAdmin(user, auth, ct);
                var dept = await db.Departments.FirstOrDefaultAsync(d => d.Id == departmentId, ct)
                           ?? throw new AppException("Отдел не найден.", 404);

                if (!string.IsNullOrWhiteSpace(body.Code))
                {
                    var code = body.Code.Trim().ToUpperInvariant();
                    if (await db.Departments.AnyAsync(d => d.Code == code && d.Id != departmentId, ct))
                        throw new AppException($"Отдел с кодом {code} уже существует.");
                    dept.Code = code;
                }
                if (!string.IsNullOrWhiteSpace(body.Name))
                    dept.Name = body.Name.Trim();
                if (body.IsActive is not null)
                    dept.IsActive = body.IsActive.Value;

                await db.SaveChangesAsync(ct);
                await audit.WriteAsync("DepartmentUpdate", "Admin", $"Обновлён отдел {dept.Code}", adminId, ct: ct);
                return Results.Ok(new { dept.Id, dept.Code, dept.Name, dept.IsActive });
            }
            catch (AppException ex) { return Results.Json(new { error = ex.Message }, statusCode: ex.StatusCode); }
        });

        admin.MapDelete("/departments/{departmentId:guid}", async (
            Guid departmentId, ClaimsPrincipal user, IAuthService auth, AppDbContext db, IAuditService audit, CancellationToken ct) =>
        {
            try
            {
                var adminId = await EnsureAdmin(user, auth, ct);
                var dept = await db.Departments.FirstOrDefaultAsync(d => d.Id == departmentId, ct)
                           ?? throw new AppException("Отдел не найден.", 404);

                if (await db.Tasks.AnyAsync(t => t.DepartmentId == departmentId, ct))
                    throw new AppException("Нельзя удалить отдел: есть связанные задачи. Сначала деактивируйте отдел или перенесите задачи.");

                if (await db.TaskTransferRequests.AnyAsync(
                        t => t.FromDepartmentId == departmentId || t.ToDepartmentId == departmentId, ct))
                    throw new AppException("Нельзя удалить отдел: есть заявки на перевод с участием этого отдела. Деактивируйте отдел.");

                var memberships = await db.UserDepartments.Where(m => m.DepartmentId == departmentId).ToListAsync(ct);
                db.UserDepartments.RemoveRange(memberships);

                var projectLinks = await db.ProjectDepartments.Where(pd => pd.DepartmentId == departmentId).ToListAsync(ct);
                db.ProjectDepartments.RemoveRange(projectLinks);

                var scopedRoles = await db.UserRoleAssignments
                    .Where(r => r.ScopeDepartmentId == departmentId).ToListAsync(ct);
                foreach (var r in scopedRoles)
                    r.ScopeDepartmentId = null;

                var scopedAccess = await db.UserAccessRoles
                    .Where(a => a.ScopeDepartmentId == departmentId).ToListAsync(ct);
                foreach (var a in scopedAccess)
                    a.ScopeDepartmentId = null;

                var code = dept.Code;
                db.Departments.Remove(dept);
                await db.SaveChangesAsync(ct);
                await audit.WriteAsync("DepartmentDelete", "Admin", $"Удалён отдел {code}", adminId, ct: ct);
                return Results.Ok(new { id = departmentId, code, removed = true });
            }
            catch (AppException ex) { return Results.Json(new { error = ex.Message }, statusCode: ex.StatusCode); }
        });

        admin.MapPost("/memberships", async (AdminMembershipRequest body, ClaimsPrincipal user, IAuthService auth, AppDbContext db, CancellationToken ct) =>
        {
            try
            {
                await EnsureAdmin(user, auth, ct);
                if (!await db.Users.AnyAsync(u => u.Id == body.UserId, ct))
                    throw new AppException("Пользователь не найден.", 404);
                if (!await db.Departments.AnyAsync(d => d.Id == body.DepartmentId, ct))
                    throw new AppException("Отдел не найден.", 404);

                var existing = await db.UserDepartments.FirstOrDefaultAsync(
                    m => m.UserId == body.UserId && m.DepartmentId == body.DepartmentId, ct);
                if (existing is null)
                {
                    db.UserDepartments.Add(new UserDepartment
                    {
                        UserId = body.UserId,
                        DepartmentId = body.DepartmentId,
                        IsPrimary = body.IsPrimary,
                        IsActive = true
                    });
                }
                else
                {
                    existing.IsActive = true;
                    existing.IsPrimary = body.IsPrimary;
                }
                await db.SaveChangesAsync(ct);
                return Results.Ok(new { ok = true });
            }
            catch (AppException ex) { return Results.Json(new { error = ex.Message }, statusCode: ex.StatusCode); }
        });

        admin.MapDelete("/memberships", async (
            Guid userId, Guid departmentId, ClaimsPrincipal user, IAuthService auth, AppDbContext db, CancellationToken ct) =>
        {
            try
            {
                await EnsureAdmin(user, auth, ct);
                var existing = await db.UserDepartments.FirstOrDefaultAsync(
                    m => m.UserId == userId && m.DepartmentId == departmentId, ct)
                    ?? throw new AppException("Членство не найдено.", 404);
                existing.IsActive = false;
                existing.IsPrimary = false;
                await db.SaveChangesAsync(ct);
                return Results.Ok(new { ok = true });
            }
            catch (AppException ex) { return Results.Json(new { error = ex.Message }, statusCode: ex.StatusCode); }
        });

        admin.MapPost("/roles", async (AdminRoleRequest body, ClaimsPrincipal user, IAuthService auth, AppDbContext db, CancellationToken ct) =>
        {
            try
            {
                var adminId = await EnsureAdmin(user, auth, ct);
                if (body.Role is SystemRole.Specialist or SystemRole.DepartmentHead && body.ScopeDepartmentId is null)
                    throw new AppException("Для Specialist/Head нужен scopeDepartmentId.");

                db.UserRoleAssignments.Add(new UserRoleAssignment
                {
                    UserId = body.UserId,
                    Role = body.Role,
                    ScopeDepartmentId = body.ScopeDepartmentId,
                    Basis = body.Basis ?? "Admin grant",
                    GrantedByUserId = adminId,
                    GrantedAt = DateTime.UtcNow,
                    ValidFrom = body.ValidFrom ?? DateTime.UtcNow,
                    ValidTo = body.ValidTo
                });
                await db.SaveChangesAsync(ct);
                return Results.Ok(new { ok = true });
            }
            catch (AppException ex) { return Results.Json(new { error = ex.Message }, statusCode: ex.StatusCode); }
        });

        admin.MapDelete("/roles/{roleId:guid}", async (
            Guid roleId, ClaimsPrincipal user, IAuthService auth, AppDbContext db, CancellationToken ct) =>
        {
            try
            {
                await EnsureAdmin(user, auth, ct);
                var role = await db.UserRoleAssignments.FirstOrDefaultAsync(r => r.Id == roleId, ct)
                           ?? throw new AppException("Роль не найдена.", 404);
                if (role.RevokedAt is not null)
                    return Results.Ok(new { ok = true });
                role.RevokedAt = DateTime.UtcNow;
                await db.SaveChangesAsync(ct);
                return Results.Ok(new { ok = true });
            }
            catch (AppException ex) { return Results.Json(new { error = ex.Message }, statusCode: ex.StatusCode); }
        });

        admin.MapGet("/permissions", async (ClaimsPrincipal user, IAuthService auth, AppDbContext db, CancellationToken ct) =>
        {
            try
            {
                await EnsureAdmin(user, auth, ct);
                return Results.Ok(await db.Permissions.AsNoTracking()
                    .OrderBy(p => p.Group).ThenBy(p => p.Name)
                    .Select(p => new { p.Id, p.Key, p.Group, p.Name, p.Description })
                    .ToListAsync(ct));
            }
            catch (AppException ex) { return Results.Json(new { error = ex.Message }, statusCode: ex.StatusCode); }
        });

        admin.MapGet("/access-roles", async (ClaimsPrincipal user, IAuthService auth, AppDbContext db, CancellationToken ct) =>
        {
            try
            {
                await EnsureAdmin(user, auth, ct);
                var roles = await db.AccessRoles.AsNoTracking()
                    .OrderByDescending(r => r.IsSystem).ThenBy(r => r.Name)
                    .Select(r => new
                    {
                        r.Id,
                        r.Code,
                        r.Name,
                        r.Description,
                        r.IsSystem,
                        r.IsActive,
                        r.RequiresDepartmentScope,
                        builtInSystemRole = r.BuiltInSystemRole != null ? r.BuiltInSystemRole.ToString() : null,
                        permissionKeys = r.Permissions.Select(p => p.Permission.Key).ToList(),
                        assignmentCount = r.UserAssignments.Count(a => a.RevokedAt == null)
                    }).ToListAsync(ct);
                return Results.Ok(roles);
            }
            catch (AppException ex) { return Results.Json(new { error = ex.Message }, statusCode: ex.StatusCode); }
        });

        admin.MapGet("/access-roles/{roleId:guid}", async (
            Guid roleId, ClaimsPrincipal user, IAuthService auth, AppDbContext db, CancellationToken ct) =>
        {
            try
            {
                await EnsureAdmin(user, auth, ct);
                var role = await db.AccessRoles.AsNoTracking()
                    .Where(r => r.Id == roleId)
                    .Select(r => new
                    {
                        r.Id,
                        r.Code,
                        r.Name,
                        r.Description,
                        r.IsSystem,
                        r.IsActive,
                        r.RequiresDepartmentScope,
                        builtInSystemRole = r.BuiltInSystemRole != null ? r.BuiltInSystemRole.ToString() : null,
                        permissionKeys = r.Permissions.Select(p => p.Permission.Key).ToList()
                    }).FirstOrDefaultAsync(ct)
                    ?? throw new AppException("Роль не найдена.", 404);
                return Results.Ok(role);
            }
            catch (AppException ex) { return Results.Json(new { error = ex.Message }, statusCode: ex.StatusCode); }
        });

        admin.MapPost("/access-roles", async (
            AdminAccessRoleRequest body, ClaimsPrincipal user, IAuthService auth, AppDbContext db, IAuditService audit, CancellationToken ct) =>
        {
            try
            {
                var adminId = await EnsureAdmin(user, auth, ct);
                var code = (body.Code ?? "").Trim().ToUpperInvariant().Replace(' ', '_');
                var name = (body.Name ?? "").Trim();
                if (string.IsNullOrWhiteSpace(code) || string.IsNullOrWhiteSpace(name))
                    throw new AppException("Укажите code и name роли.");
                if (await db.AccessRoles.AnyAsync(r => r.Code == code, ct))
                    throw new AppException($"Роль с кодом {code} уже существует.");

                var role = new AccessRole
                {
                    Code = code,
                    Name = name,
                    Description = body.Description?.Trim(),
                    IsSystem = false,
                    IsActive = true,
                    RequiresDepartmentScope = body.RequiresDepartmentScope ?? false
                };
                db.AccessRoles.Add(role);
                await db.SaveChangesAsync(ct);

                if (body.PermissionKeys is { Count: > 0 })
                    await ReplaceRolePermissionsAsync(db, role.Id, body.PermissionKeys, ct);

                await audit.WriteAsync("AccessRoleCreate", "Admin", $"Создана роль {code}", adminId, ct: ct);
                return Results.Ok(new { role.Id, role.Code, role.Name, role.RequiresDepartmentScope });
            }
            catch (AppException ex) { return Results.Json(new { error = ex.Message }, statusCode: ex.StatusCode); }
        });

        admin.MapPut("/access-roles/{roleId:guid}", async (
            Guid roleId,
            AdminAccessRoleRequest body,
            ClaimsPrincipal user,
            IAuthService auth,
            AppDbContext db,
            IAuditService audit,
            CancellationToken ct) =>
        {
            try
            {
                var adminId = await EnsureAdmin(user, auth, ct);
                var role = await db.AccessRoles.FirstOrDefaultAsync(r => r.Id == roleId, ct)
                           ?? throw new AppException("Роль не найдена.", 404);

                if (!string.IsNullOrWhiteSpace(body.Name))
                    role.Name = body.Name.Trim();
                if (body.Description is not null)
                    role.Description = body.Description.Trim();
                if (body.IsActive is not null)
                    role.IsActive = body.IsActive.Value;
                if (!role.IsSystem && body.RequiresDepartmentScope is not null)
                    role.RequiresDepartmentScope = body.RequiresDepartmentScope.Value;
                if (!role.IsSystem && !string.IsNullOrWhiteSpace(body.Code))
                {
                    var code = body.Code.Trim().ToUpperInvariant().Replace(' ', '_');
                    if (await db.AccessRoles.AnyAsync(r => r.Code == code && r.Id != roleId, ct))
                        throw new AppException($"Роль с кодом {code} уже существует.");
                    role.Code = code;
                }

                await db.SaveChangesAsync(ct);

                if (body.PermissionKeys is not null)
                    await ReplaceRolePermissionsAsync(db, role.Id, body.PermissionKeys, ct);

                await audit.WriteAsync("AccessRoleUpdate", "Admin", $"Обновлена роль {role.Code}", adminId, ct: ct);
                return Results.Ok(new { role.Id, role.Code, role.Name, role.IsActive, role.RequiresDepartmentScope });
            }
            catch (AppException ex) { return Results.Json(new { error = ex.Message }, statusCode: ex.StatusCode); }
        });

        admin.MapDelete("/access-roles/{roleId:guid}", async (
            Guid roleId, ClaimsPrincipal user, IAuthService auth, AppDbContext db, IAuditService audit, CancellationToken ct) =>
        {
            try
            {
                var adminId = await EnsureAdmin(user, auth, ct);
                var role = await db.AccessRoles.FirstOrDefaultAsync(r => r.Id == roleId, ct)
                           ?? throw new AppException("Роль не найдена.", 404);
                if (role.IsSystem)
                    throw new AppException("Системную роль нельзя удалить. Можно изменить права или отключить назначения у пользователей.");

                var permissions = await db.AccessRolePermissions.Where(p => p.AccessRoleId == roleId).ToListAsync(ct);
                db.AccessRolePermissions.RemoveRange(permissions);

                var assignments = await db.UserAccessRoles.Where(a => a.AccessRoleId == roleId).ToListAsync(ct);
                db.UserAccessRoles.RemoveRange(assignments);

                var code = role.Code;
                db.AccessRoles.Remove(role);
                await db.SaveChangesAsync(ct);
                await audit.WriteAsync("AccessRoleDelete", "Admin", $"Удалена роль {code}", adminId, ct: ct);
                return Results.Ok(new { id = roleId, code, removed = true });
            }
            catch (AppException ex) { return Results.Json(new { error = ex.Message }, statusCode: ex.StatusCode); }
        });

        admin.MapPost("/access-role-assignments", async (
            AdminAccessRoleAssignmentRequest body,
            ClaimsPrincipal user,
            IAuthService auth,
            AppDbContext db,
            CancellationToken ct) =>
        {
            try
            {
                var adminId = await EnsureAdmin(user, auth, ct);
                var accessRole = await db.AccessRoles.FirstOrDefaultAsync(r => r.Id == body.AccessRoleId && r.IsActive, ct)
                                 ?? throw new AppException("Роль не найдена.", 404);
                if (!await db.Users.AnyAsync(u => u.Id == body.UserId, ct))
                    throw new AppException("Пользователь не найден.", 404);
                if (accessRole.RequiresDepartmentScope && body.ScopeDepartmentId is null)
                    throw new AppException("Для этой роли нужен scopeDepartmentId.");

                var scopeId = accessRole.RequiresDepartmentScope ? body.ScopeDepartmentId : null;

                db.UserAccessRoles.Add(new UserAccessRole
                {
                    UserId = body.UserId,
                    AccessRoleId = body.AccessRoleId,
                    ScopeDepartmentId = scopeId,
                    Basis = body.Basis ?? "Admin grant",
                    GrantedByUserId = adminId,
                    GrantedAt = DateTime.UtcNow,
                    ValidFrom = DateTime.UtcNow
                });

                if (accessRole.BuiltInSystemRole is SystemRole builtIn)
                {
                    db.UserRoleAssignments.Add(new UserRoleAssignment
                    {
                        UserId = body.UserId,
                        Role = builtIn,
                        ScopeDepartmentId = scopeId,
                        Basis = body.Basis ?? $"AccessRole {accessRole.Code}",
                        GrantedByUserId = adminId,
                        GrantedAt = DateTime.UtcNow,
                        ValidFrom = DateTime.UtcNow
                    });
                }

                await db.SaveChangesAsync(ct);
                return Results.Ok(new { ok = true });
            }
            catch (AppException ex) { return Results.Json(new { error = ex.Message }, statusCode: ex.StatusCode); }
        });

        admin.MapDelete("/access-role-assignments/{assignmentId:guid}", async (
            Guid assignmentId, ClaimsPrincipal user, IAuthService auth, AppDbContext db, CancellationToken ct) =>
        {
            try
            {
                await EnsureAdmin(user, auth, ct);
                var assign = await db.UserAccessRoles.FirstOrDefaultAsync(a => a.Id == assignmentId, ct)
                             ?? throw new AppException("Назначение не найдено.", 404);
                assign.RevokedAt = DateTime.UtcNow;
                await db.SaveChangesAsync(ct);
                return Results.Ok(new { ok = true });
            }
            catch (AppException ex) { return Results.Json(new { error = ex.Message }, statusCode: ex.StatusCode); }
        });

        admin.MapGet("/users/{userId:guid}/access-roles", async (
            Guid userId, ClaimsPrincipal user, IAuthService auth, AppDbContext db, CancellationToken ct) =>
        {
            try
            {
                await EnsureAdmin(user, auth, ct);
                var list = await db.UserAccessRoles.AsNoTracking()
                    .Where(a => a.UserId == userId && a.RevokedAt == null)
                    .Select(a => new
                    {
                        a.Id,
                        a.AccessRoleId,
                        roleCode = a.AccessRole.Code,
                        roleName = a.AccessRole.Name,
                        a.ScopeDepartmentId,
                        scopeCode = a.ScopeDepartment != null ? a.ScopeDepartment.Code : null,
                        a.Basis,
                        a.GrantedAt,
                        requiresDepartmentScope = a.AccessRole.RequiresDepartmentScope
                    }).ToListAsync(ct);
                return Results.Ok(list);
            }
            catch (AppException ex) { return Results.Json(new { error = ex.Message }, statusCode: ex.StatusCode); }
        });

        admin.MapGet("/tasks", async (
            Guid? departmentId,
            Guid? userId,
            DateTime? from,
            DateTime? to,
            string? status,
            ClaimsPrincipal user,
            IAuthService auth,
            AppDbContext db,
            CancellationToken ct) =>
        {
            try
            {
                await EnsureAdmin(user, auth, ct);
                var q = db.Tasks.AsNoTracking()
                    .Include(t => t.Assignee)
                    .Include(t => t.Department)
                    .AsQueryable();

                if (departmentId is Guid dId)
                    q = q.Where(t => t.DepartmentId == dId);
                if (userId is Guid uId)
                    q = q.Where(t => t.AssigneeId == uId || t.RequesterUserId == uId || t.CreatedByUserId == uId);
                if (from is DateTime fromDt)
                    q = q.Where(t => t.CreatedAt >= fromDt.ToUniversalTime());
                if (to is DateTime toDt)
                    q = q.Where(t => t.CreatedAt <= toDt.ToUniversalTime().AddDays(1).AddTicks(-1));
                if (!string.IsNullOrWhiteSpace(status) && Enum.TryParse<WorkTaskStatus>(status, true, out var st))
                    q = q.Where(t => t.Status == st);

                var tasks = await q.OrderByDescending(t => t.CreatedAt).Take(500)
                    .Select(t => new
                    {
                        t.Id,
                        t.Title,
                        status = t.Status.ToString(),
                        priority = t.Priority.ToString(),
                        source = t.Source.ToString(),
                        workType = t.WorkType.ToString(),
                        t.DepartmentId,
                        departmentCode = t.Department.Code,
                        assignee = t.Assignee != null ? t.Assignee.Login : null,
                        t.AssigneeId,
                        t.RequesterUserId,
                        t.ProjectId,
                        t.ParentTaskId,
                        t.DueAt,
                        t.CreatedAt,
                        t.CompletedAt,
                        t.CompletedOvertime
                    }).ToListAsync(ct);

                return Results.Ok(new { tasks, count = tasks.Count });
            }
            catch (AppException ex) { return Results.Json(new { error = ex.Message }, statusCode: ex.StatusCode); }
        });

        admin.MapGet("/policies", async (ClaimsPrincipal user, IAuthService auth, AppDbContext db, CancellationToken ct) =>
        {
            try
            {
                await EnsureAdmin(user, auth, ct);
                return Results.Ok(await db.SystemPolicies.AsNoTracking()
                    .OrderBy(p => p.Key)
                    .Select(p => new { p.Id, p.Key, p.Value, p.Description })
                    .ToListAsync(ct));
            }
            catch (AppException ex) { return Results.Json(new { error = ex.Message }, statusCode: ex.StatusCode); }
        });

        admin.MapGet("/integrations/ldap", async (
            ClaimsPrincipal user, IAuthService auth, Pm.Application.Integrations.IIntegrationSettingsService integrations, CancellationToken ct) =>
        {
            try
            {
                await EnsureAdmin(user, auth, ct);
                return Results.Ok(await integrations.GetLdapAsync(ct));
            }
            catch (AppException ex) { return Results.Json(new { error = ex.Message }, statusCode: ex.StatusCode); }
        });

        admin.MapPut("/integrations/ldap", async (
            Pm.Application.Integrations.LdapSettingsUpdateRequest body,
            ClaimsPrincipal user,
            IAuthService auth,
            Pm.Application.Integrations.IIntegrationSettingsService integrations,
            IAuditService audit,
            CancellationToken ct) =>
        {
            try
            {
                var adminId = await EnsureAdmin(user, auth, ct);
                var saved = await integrations.SaveLdapAsync(body, ct);
                await audit.WriteAsync("IntegrationLdapUpdate", "Admin", "Обновлены настройки LDAP", adminId, ct: ct);
                return Results.Ok(saved);
            }
            catch (AppException ex) { return Results.Json(new { error = ex.Message }, statusCode: ex.StatusCode); }
        });

        admin.MapGet("/integrations/smtp", async (
            ClaimsPrincipal user, IAuthService auth, Pm.Application.Integrations.IIntegrationSettingsService integrations, CancellationToken ct) =>
        {
            try
            {
                await EnsureAdmin(user, auth, ct);
                return Results.Ok(await integrations.GetSmtpAsync(ct));
            }
            catch (AppException ex) { return Results.Json(new { error = ex.Message }, statusCode: ex.StatusCode); }
        });

        admin.MapPut("/integrations/smtp", async (
            Pm.Application.Integrations.SmtpSettingsUpdateRequest body,
            ClaimsPrincipal user,
            IAuthService auth,
            Pm.Application.Integrations.IIntegrationSettingsService integrations,
            IAuditService audit,
            CancellationToken ct) =>
        {
            try
            {
                var adminId = await EnsureAdmin(user, auth, ct);
                var saved = await integrations.SaveSmtpAsync(body, ct);
                await audit.WriteAsync("IntegrationSmtpUpdate", "Admin", "Обновлены настройки SMTP", adminId, ct: ct);
                return Results.Ok(saved);
            }
            catch (AppException ex) { return Results.Json(new { error = ex.Message }, statusCode: ex.StatusCode); }
        });

        admin.MapPut("/policies/{key}", async (string key, AdminPolicyRequest body, ClaimsPrincipal user, IAuthService auth, AppDbContext db, CancellationToken ct) =>
        {
            try
            {
                await EnsureAdmin(user, auth, ct);
                var policy = await db.SystemPolicies.FirstOrDefaultAsync(p => p.Key == key, ct)
                             ?? throw new AppException("Политика не найдена.", 404);
                policy.Value = body.Value;
                if (body.Description is not null) policy.Description = body.Description;
                await db.SaveChangesAsync(ct);
                return Results.Ok(new { policy.Key, policy.Value, policy.Description });
            }
            catch (AppException ex) { return Results.Json(new { error = ex.Message }, statusCode: ex.StatusCode); }
        });

        admin.MapPost("/jobs/retention/run", async (
            ClaimsPrincipal user,
            IAuthService auth,
            Pm.Infrastructure.Jobs.ArtifactRetentionService job,
            IAuditService audit,
            CancellationToken ct) =>
        {
            try
            {
                var adminId = await EnsureAdmin(user, auth, ct);
                await job.RunOnceAsync(ct);
                await audit.WriteAsync("RetentionRun", "Ops", "Manual retention job", adminId, ct: ct);
                return Results.Ok(new { ok = true });
            }
            catch (AppException ex) { return Results.Json(new { error = ex.Message }, statusCode: ex.StatusCode); }
        });

        admin.MapGet("/audit", async (ClaimsPrincipal user, IAuthService auth, IAuditService audit, int? take, CancellationToken ct) =>
        {
            try
            {
                var id = user.GetUserId() ?? throw new AppException("Unauthorized", 401);
                var actor = await auth.GetActorAsync(id, ct) ?? throw new AppException("Unauthorized", 401);
                if (!actor.IsAdmin && !AuthorizationGuard.Allows(actor, PermissionKeys.ViewAudit))
                    throw new AppException("Нет права ViewAudit.", 403);
                return Results.Ok(await audit.ListAsync(take ?? 100, ct));
            }
            catch (AppException ex) { return Results.Json(new { error = ex.Message }, statusCode: ex.StatusCode); }
        });

        return app;
    }

    private static async Task ReplaceRolePermissionsAsync(
        AppDbContext db, Guid roleId, IReadOnlyList<string> permissionKeys, CancellationToken ct)
    {
        var existing = await db.AccessRolePermissions.Where(p => p.AccessRoleId == roleId).ToListAsync(ct);
        db.AccessRolePermissions.RemoveRange(existing);
        var keys = permissionKeys.Distinct(StringComparer.Ordinal).ToList();
        var perms = await db.Permissions.Where(p => keys.Contains(p.Key)).ToListAsync(ct);
        foreach (var p in perms)
        {
            db.AccessRolePermissions.Add(new AccessRolePermission
            {
                AccessRoleId = roleId,
                PermissionId = p.Id
            });
        }
        await db.SaveChangesAsync(ct);
    }

    private static async Task<Guid> EnsureAdmin(ClaimsPrincipal user, IAuthService auth, CancellationToken ct)
    {
        var id = user.GetUserId() ?? throw new AppException("Unauthorized", 401);
        var actor = await auth.GetActorAsync(id, ct) ?? throw new AppException("Unauthorized", 401);
        AuthorizationGuard.EnsureAdmin(actor);
        return id;
    }
}

public sealed record AdminMembershipRequest(Guid UserId, Guid DepartmentId, bool IsPrimary);
public sealed record AdminRoleRequest(Guid UserId, SystemRole Role, Guid? ScopeDepartmentId, string? Basis, DateTime? ValidFrom, DateTime? ValidTo);
public sealed record AdminPolicyRequest(string Value, string? Description);
public sealed record AdminDepartmentRequest(string? Code, string? Name, bool? IsActive);
public sealed record AdminUserUpdateRequest(string? DisplayName, string? Email, bool? IsActive);
public sealed record AdminUserCreateRequest(string Login, string DisplayName, string? Email, string Password);
public sealed record AdminAccessRoleRequest(
    string? Code,
    string? Name,
    string? Description,
    bool? IsActive,
    bool? RequiresDepartmentScope,
    IReadOnlyList<string>? PermissionKeys);
public sealed record AdminAccessRoleAssignmentRequest(
    Guid UserId,
    Guid AccessRoleId,
    Guid? ScopeDepartmentId,
    string? Basis);
