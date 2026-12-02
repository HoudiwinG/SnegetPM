using Microsoft.EntityFrameworkCore;
using Pm.Domain.Entities;

namespace Pm.Infrastructure.Persistence;

public class AppDbContext(DbContextOptions<AppDbContext> options) : DbContext(options)
{
    public DbSet<User> Users => Set<User>();
    public DbSet<Department> Departments => Set<Department>();
    public DbSet<UserDepartment> UserDepartments => Set<UserDepartment>();
    public DbSet<UserRoleAssignment> UserRoleAssignments => Set<UserRoleAssignment>();
    public DbSet<Portfolio> Portfolios => Set<Portfolio>();
    public DbSet<Project> Projects => Set<Project>();
    public DbSet<ProjectDepartment> ProjectDepartments => Set<ProjectDepartment>();
    public DbSet<ProjectFile> ProjectFiles => Set<ProjectFile>();
    public DbSet<WorkTask> Tasks => Set<WorkTask>();
    public DbSet<Artifact> Artifacts => Set<Artifact>();
    public DbSet<Effect> Effects => Set<Effect>();
    public DbSet<TaskComment> TaskComments => Set<TaskComment>();
    public DbSet<WorkEvent> WorkEvents => Set<WorkEvent>();
    public DbSet<TaskTransferRequest> TaskTransferRequests => Set<TaskTransferRequest>();
    public DbSet<TaskDependency> TaskDependencies => Set<TaskDependency>();
    public DbSet<ProjectTemplate> ProjectTemplates => Set<ProjectTemplate>();
    public DbSet<ProjectTemplateNode> ProjectTemplateNodes => Set<ProjectTemplateNode>();
    public DbSet<WebhookSubscription> WebhookSubscriptions => Set<WebhookSubscription>();
    public DbSet<Notification> Notifications => Set<Notification>();
    public DbSet<SystemPolicy> SystemPolicies => Set<SystemPolicy>();
    public DbSet<AuditEvent> AuditEvents => Set<AuditEvent>();
    public DbSet<AccessRole> AccessRoles => Set<AccessRole>();
    public DbSet<PermissionDefinition> Permissions => Set<PermissionDefinition>();
    public DbSet<AccessRolePermission> AccessRolePermissions => Set<AccessRolePermission>();
    public DbSet<UserAccessRole> UserAccessRoles => Set<UserAccessRole>();

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        modelBuilder.ApplyConfigurationsFromAssembly(typeof(AppDbContext).Assembly);
        base.OnModelCreating(modelBuilder);
    }
}
