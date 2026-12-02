using Microsoft.EntityFrameworkCore;
using Pm.Domain.Entities;
using Pm.Domain.Enums;
using Pm.Infrastructure.Auth;

namespace Pm.Infrastructure.Persistence;

public static class SeedData
{
    public static class Ids
    {
        public static readonly Guid Admin = Guid.Parse("11111111-1111-1111-1111-111111111101");
        public static readonly Guid Director = Guid.Parse("11111111-1111-1111-1111-111111111102");
        public static readonly Guid Pm = Guid.Parse("11111111-1111-1111-1111-111111111103");
        public static readonly Guid HeadIt = Guid.Parse("11111111-1111-1111-1111-111111111104");
        public static readonly Guid HeadKipia = Guid.Parse("11111111-1111-1111-1111-111111111105");
        public static readonly Guid SpecialistDual = Guid.Parse("11111111-1111-1111-1111-111111111106");
        public static readonly Guid SpecialistIt = Guid.Parse("11111111-1111-1111-1111-111111111107");
        public static readonly Guid SpecialistKipia = Guid.Parse("11111111-1111-1111-1111-111111111108");
        public static readonly Guid Requester = Guid.Parse("11111111-1111-1111-1111-111111111109");

        public static readonly Guid DeptIt = Guid.Parse("22222222-2222-2222-2222-222222222201");
        public static readonly Guid DeptKipia = Guid.Parse("22222222-2222-2222-2222-222222222202");

        public static readonly Guid PortfolioDefault = Guid.Parse("33333333-3333-3333-3333-333333333301");
        public static readonly Guid ProjectCross = Guid.Parse("33333333-3333-3333-3333-333333333302");

        public static readonly Guid TaskItBacklog = Guid.Parse("44444444-4444-4444-4444-444444444401");
        public static readonly Guid TaskKipiaAssigned = Guid.Parse("44444444-4444-4444-4444-444444444402");
        public static readonly Guid TaskProject = Guid.Parse("44444444-4444-4444-4444-444444444403");
    }

    public static string? TryGetAdminPassword() =>
        Environment.GetEnvironmentVariable("ADMIN_PASSWORD");

    public static async Task EnsureSeededAsync(AppDbContext db, CancellationToken ct = default)
    {
        if (await db.Users.AnyAsync(ct))
        {
            await EnsurePolicyAsync(db, ct);
            await RbacSeed.EnsureAsync(db, ct);
            await EnsureAdminStateAsync(db, ct);
            await CleanupLocalUsersAsync(db, ct);
            await EnsureDemoTemplateAsync(db, ct);
            return;
        }

        db.Users.Add(AdminUser());
        db.UserRoleAssignments.Add(Role(Ids.Admin, SystemRole.Admin, null, "Системная учётная запись"));

        db.SystemPolicies.AddRange(
            new SystemPolicy
            {
                Id = Guid.Parse("55555555-5555-5555-5555-555555555501"),
                Key = "SubtaskMaxDepth",
                Value = "5",
                Description = "Максимальная глубина дерева подзадач"
            },
            new SystemPolicy
            {
                Id = Guid.Parse("55555555-5555-5555-5555-555555555502"),
                Key = "AllowPersonalTasks",
                Value = "false",
                Description = "Разрешить специалисту создавать личные задачи себе"
            },
            new SystemPolicy
            {
                Id = Guid.Parse("55555555-5555-5555-5555-555555555503"),
                Key = "ArtifactMaxUploadBytes",
                Value = "20971520",
                Description = "Лимит файла артефакта (20 МБ)"
            },
            new SystemPolicy
            {
                Id = Guid.Parse("55555555-5555-5555-5555-555555555504"),
                Key = "WorkHours",
                Value = "Mon-Fri 08:00-16:30",
                Description = "Рабочее окно для SLA и сверхурочного Done"
            },
            new SystemPolicy
            {
                Id = Guid.Parse("55555555-5555-5555-5555-555555555505"),
                Key = "SpecialistWipLimit",
                Value = "25",
                Description = "Максимум открытых задач на исполнителя (WIP)"
            });

        await db.SaveChangesAsync(ct);
        await EnsurePolicyAsync(db, ct);
        await RbacSeed.EnsureAsync(db, ct);
        await EnsureDemoTemplateAsync(db, ct);
    }

    private static async Task EnsureDemoTemplateAsync(AppDbContext db, CancellationToken ct)
    {
        var templateId = Guid.Parse("66666666-6666-6666-6666-666666666601");
        if (await db.ProjectTemplates.AnyAsync(t => t.Id == templateId || t.Code == "DEMO-WBS", ct))
            return;

        var rootId = Guid.Parse("66666666-6666-6666-6666-666666666611");
        var childAId = Guid.Parse("66666666-6666-6666-6666-666666666612");
        var childBId = Guid.Parse("66666666-6666-6666-6666-666666666613");

        db.ProjectTemplates.Add(new ProjectTemplate
        {
            Id = templateId,
            Code = "DEMO-WBS",
            Name = "Демо-проект (WBS)",
            Description = "Шаблон с корневой задачей и двумя подзадачами",
            IsActive = true,
            Nodes =
            {
                new ProjectTemplateNode
                {
                    Id = rootId,
                    TemplateId = templateId,
                    Title = "Инициация проекта",
                    Purpose = "Подготовить рамки и план работ",
                    DoneCriteria = "Утверждён план и назначены ответственные",
                    SortOrder = 1
                },
                new ProjectTemplateNode
                {
                    Id = childAId,
                    TemplateId = templateId,
                    ParentNodeId = rootId,
                    Title = "Сбор требований",
                    Purpose = "Зафиксировать бизнес-требования",
                    DoneCriteria = "Согласованный список требований",
                    SortOrder = 2,
                    DefaultDepartmentCode = "IT"
                },
                new ProjectTemplateNode
                {
                    Id = childBId,
                    TemplateId = templateId,
                    ParentNodeId = rootId,
                    Title = "Техническое проектирование",
                    Purpose = "Описать решение и интерфейсы",
                    DoneCriteria = "Согласованный технический дизайн",
                    SortOrder = 3,
                    DefaultDepartmentCode = "IT"
                }
            }
        });
        await db.SaveChangesAsync(ct);
    }

    private static async Task EnsurePolicyAsync(AppDbContext db, CancellationToken ct)
    {
        var existing = await db.SystemPolicies.FirstOrDefaultAsync(p => p.Key == "SpecialistWipLimit", ct);
        if (existing is null)
        {
            db.SystemPolicies.Add(new SystemPolicy
            {
                Id = Guid.Parse("55555555-5555-5555-5555-555555555505"),
                Key = "SpecialistWipLimit",
                Value = "25",
                Description = "Максимум открытых задач на исполнителя (WIP)"
            });
            await db.SaveChangesAsync(ct);
        }
        else if (int.TryParse(existing.Value, out var cur) && cur < 25)
        {
            existing.Value = "25";
            await db.SaveChangesAsync(ct);
        }
    }

    private static async Task EnsureAdminStateAsync(AppDbContext db, CancellationToken ct)
    {
        var admin = await db.Users.FirstOrDefaultAsync(u => u.Login == "admin", ct);
        if (admin is null) return;
        var password = TryGetAdminPassword();
        if (!string.IsNullOrWhiteSpace(password))
            admin.PasswordHash = PasswordSecurity.HashPassword(admin, password);
        admin.IsActive = true;
        await db.SaveChangesAsync(ct);
    }

    private static async Task CleanupLocalUsersAsync(AppDbContext db, CancellationToken ct)
    {
        var users = await db.Users
            .Include(u => u.Departments)
            .Include(u => u.RoleAssignments)
            .Include(u => u.AccessRoles)
            .Where(u => u.Login != "admin"
                && !u.Login.StartsWith("demo.")
                && u.PasswordHash != PasswordSecurity.LdapProvisionedMarker
                && u.PasswordHash != "")
            .ToListAsync(ct);

        foreach (var user in users)
        {
            var hasHistory =
                await db.Tasks.AnyAsync(t => t.CreatedByUserId == user.Id || t.AssigneeId == user.Id || t.RequesterUserId == user.Id, ct)
                || await db.Artifacts.AnyAsync(a => a.UploadedByUserId == user.Id, ct)
                || await db.Effects.AnyAsync(e => e.RecordedByUserId == user.Id, ct)
                || await db.TaskComments.AnyAsync(c => c.AuthorUserId == user.Id, ct)
                || await db.TaskTransferRequests.AnyAsync(t => t.InitiatorUserId == user.Id, ct)
                || await db.Projects.AnyAsync(p => p.CreatedByUserId == user.Id, ct)
                || await db.WorkEvents.AnyAsync(e => e.ActorUserId == user.Id, ct)
                || await db.Notifications.AnyAsync(n => n.UserId == user.Id || n.ActorUserId == user.Id, ct)
                || await db.UserRoleAssignments.AnyAsync(r => r.GrantedByUserId == user.Id || r.UserId == user.Id, ct)
                || await db.UserAccessRoles.AnyAsync(r => r.GrantedByUserId == user.Id || r.UserId == user.Id, ct);

            if (!hasHistory)
            {
                db.UserDepartments.RemoveRange(user.Departments);
                db.UserRoleAssignments.RemoveRange(user.RoleAssignments);
                db.UserAccessRoles.RemoveRange(user.AccessRoles);
                db.Users.Remove(user);
                continue;
            }

            foreach (var membership in user.Departments)
                membership.IsActive = false;
            foreach (var role in user.RoleAssignments.Where(r => r.RevokedAt == null))
                role.RevokedAt = DateTime.UtcNow;
            foreach (var access in user.AccessRoles.Where(r => r.RevokedAt == null))
                access.RevokedAt = DateTime.UtcNow;
            user.IsActive = false;
            user.PasswordHash = "LOCAL_ACCOUNT_REMOVED";
        }

        await db.SaveChangesAsync(ct);
    }

    private static User AdminUser()
    {
        var password = TryGetAdminPassword()
            ?? throw new InvalidOperationException(
                "ADMIN_PASSWORD must be set in .env for initial admin creation.");
        var stub = new User
        {
            Id = Ids.Admin,
            Login = "admin",
            DisplayName = "Администратор",
            Email = "admin@example.local"
        };
        return new User
        {
            Id = Ids.Admin,
            Login = "admin",
            DisplayName = "Администратор",
            Email = "admin@example.local",
            PasswordHash = PasswordSecurity.HashPassword(stub, password),
            IsActive = true,
            CreatedAt = DateTime.UtcNow
        };
    }

    private static UserRoleAssignment Role(Guid userId, SystemRole role, Guid? scopeDeptId, string basis) => new()
    {
        Id = Guid.NewGuid(),
        UserId = userId,
        Role = role,
        ScopeDepartmentId = scopeDeptId,
        Basis = basis,
        GrantedByUserId = Ids.Admin,
        GrantedAt = DateTime.UtcNow,
        ValidFrom = DateTime.UtcNow.AddYears(-1)
    };

    private static WorkEvent Event(Guid taskId, Guid actorId, string type, string summary, DateTime at) => new()
    {
        Id = Guid.NewGuid(),
        TaskId = taskId,
        ActorUserId = actorId,
        EventType = type,
        Summary = summary,
        OccurredAt = at
    };
}
