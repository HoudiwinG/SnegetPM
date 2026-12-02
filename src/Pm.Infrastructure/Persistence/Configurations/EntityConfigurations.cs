using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using Pm.Domain.Entities;

namespace Pm.Infrastructure.Persistence.Configurations;

public class UserConfiguration : IEntityTypeConfiguration<User>
{
    public void Configure(EntityTypeBuilder<User> builder)
    {
        builder.ToTable("users");
        builder.HasKey(x => x.Id);
        builder.Property(x => x.Login).HasMaxLength(64).IsRequired();
        builder.HasIndex(x => x.Login).IsUnique();
        builder.Property(x => x.DisplayName).HasMaxLength(200).IsRequired();
        builder.Property(x => x.Email).HasMaxLength(256).IsRequired();
        builder.Property(x => x.PasswordHash).HasMaxLength(500).IsRequired();
    }
}

public class DepartmentConfiguration : IEntityTypeConfiguration<Department>
{
    public void Configure(EntityTypeBuilder<Department> builder)
    {
        builder.ToTable("departments");
        builder.HasKey(x => x.Id);
        builder.Property(x => x.Code).HasMaxLength(32).IsRequired();
        builder.HasIndex(x => x.Code).IsUnique();
        builder.Property(x => x.Name).HasMaxLength(200).IsRequired();
    }
}

public class UserDepartmentConfiguration : IEntityTypeConfiguration<UserDepartment>
{
    public void Configure(EntityTypeBuilder<UserDepartment> builder)
    {
        builder.ToTable("user_departments");
        builder.HasKey(x => new { x.UserId, x.DepartmentId });
        builder.HasOne(x => x.User).WithMany(x => x.Departments).HasForeignKey(x => x.UserId);
        builder.HasOne(x => x.Department).WithMany(x => x.Members).HasForeignKey(x => x.DepartmentId);
    }
}

public class UserRoleAssignmentConfiguration : IEntityTypeConfiguration<UserRoleAssignment>
{
    public void Configure(EntityTypeBuilder<UserRoleAssignment> builder)
    {
        builder.ToTable("user_role_assignments");
        builder.HasKey(x => x.Id);
        builder.Property(x => x.Role).HasConversion<string>().HasMaxLength(32);
        builder.Property(x => x.Basis).HasMaxLength(500);
        builder.HasOne(x => x.User).WithMany(x => x.RoleAssignments).HasForeignKey(x => x.UserId);
        builder.HasOne(x => x.ScopeDepartment).WithMany().HasForeignKey(x => x.ScopeDepartmentId);
        builder.HasOne(x => x.GrantedBy).WithMany().HasForeignKey(x => x.GrantedByUserId)
            .OnDelete(DeleteBehavior.SetNull);
        builder.HasIndex(x => new { x.UserId, x.Role, x.ScopeDepartmentId });
    }
}

public class PortfolioConfiguration : IEntityTypeConfiguration<Portfolio>
{
    public void Configure(EntityTypeBuilder<Portfolio> builder)
    {
        builder.ToTable("portfolios");
        builder.HasKey(x => x.Id);
        builder.Property(x => x.Title).HasMaxLength(200).IsRequired();
    }
}

public class ProjectConfiguration : IEntityTypeConfiguration<Project>
{
    public void Configure(EntityTypeBuilder<Project> builder)
    {
        builder.ToTable("projects");
        builder.HasKey(x => x.Id);
        builder.Property(x => x.Title).HasMaxLength(300).IsRequired();
        builder.Property(x => x.RagStatus).HasConversion<string>().HasMaxLength(16);
        builder.Property(x => x.ExternalId).HasMaxLength(200);
        builder.Property(x => x.ErpMetadataJson);
        builder.HasOne(x => x.CreatedBy).WithMany().HasForeignKey(x => x.CreatedByUserId)
            .OnDelete(DeleteBehavior.Restrict);
        builder.HasOne(x => x.Portfolio).WithMany(x => x.Projects).HasForeignKey(x => x.PortfolioId);
        builder.HasIndex(x => x.ExternalId);
    }
}

public class ProjectDepartmentConfiguration : IEntityTypeConfiguration<ProjectDepartment>
{
    public void Configure(EntityTypeBuilder<ProjectDepartment> builder)
    {
        builder.ToTable("project_departments");
        builder.HasKey(x => new { x.ProjectId, x.DepartmentId });
        builder.Property(x => x.Status).HasConversion<string>().HasMaxLength(16);
        builder.HasOne(x => x.Project).WithMany(x => x.Departments).HasForeignKey(x => x.ProjectId);
        builder.HasOne(x => x.Department).WithMany(x => x.Projects).HasForeignKey(x => x.DepartmentId);
        builder.HasOne(x => x.RequestedBy).WithMany().HasForeignKey(x => x.RequestedByUserId)
            .OnDelete(DeleteBehavior.SetNull);
    }
}

public class ProjectFileConfiguration : IEntityTypeConfiguration<ProjectFile>
{
    public void Configure(EntityTypeBuilder<ProjectFile> builder)
    {
        builder.ToTable("project_files");
        builder.HasKey(x => x.Id);
        builder.Property(x => x.StorageKey).HasMaxLength(500).IsRequired();
        builder.Property(x => x.FileName).HasMaxLength(500).IsRequired();
        builder.Property(x => x.ContentType).HasMaxLength(200);
        builder.HasOne(x => x.Project).WithMany(x => x.Files).HasForeignKey(x => x.ProjectId)
            .OnDelete(DeleteBehavior.Cascade);
        builder.HasOne(x => x.UploadedBy).WithMany().HasForeignKey(x => x.UploadedByUserId)
            .OnDelete(DeleteBehavior.Restrict);
        builder.HasIndex(x => x.ProjectId);
    }
}

public class WorkTaskConfiguration : IEntityTypeConfiguration<WorkTask>
{
    public void Configure(EntityTypeBuilder<WorkTask> builder)
    {
        builder.ToTable("tasks");
        builder.HasKey(x => x.Id);
        builder.Property(x => x.Title).HasMaxLength(300).IsRequired();
        builder.Property(x => x.Purpose).HasMaxLength(4000).IsRequired();
        builder.Property(x => x.DoneCriteria).HasMaxLength(4000).IsRequired();
        builder.Property(x => x.WorkType).HasConversion<string>().HasMaxLength(32);
        builder.Property(x => x.Priority).HasConversion<string>().HasMaxLength(8);
        builder.Property(x => x.Status).HasConversion<string>().HasMaxLength(32);
        builder.Property(x => x.Source).HasConversion<string>().HasMaxLength(32);
        builder.Property(x => x.ReviewComment).HasMaxLength(2000);
        builder.Property(x => x.ExternalId).HasMaxLength(200);

        builder.HasOne(x => x.Department).WithMany().HasForeignKey(x => x.DepartmentId)
            .OnDelete(DeleteBehavior.Restrict);
        builder.HasOne(x => x.Project).WithMany(x => x.Tasks).HasForeignKey(x => x.ProjectId)
            .OnDelete(DeleteBehavior.SetNull);
        builder.HasOne(x => x.ParentTask).WithMany(x => x.Subtasks).HasForeignKey(x => x.ParentTaskId)
            .OnDelete(DeleteBehavior.Restrict);
        builder.HasOne(x => x.Assignee).WithMany().HasForeignKey(x => x.AssigneeId)
            .OnDelete(DeleteBehavior.SetNull);
        builder.HasOne(x => x.Requester).WithMany().HasForeignKey(x => x.RequesterUserId)
            .OnDelete(DeleteBehavior.SetNull);
        builder.HasOne(x => x.CreatedBy).WithMany().HasForeignKey(x => x.CreatedByUserId)
            .OnDelete(DeleteBehavior.Restrict);

        builder.HasIndex(x => new { x.DepartmentId, x.Status });
        builder.HasIndex(x => x.AssigneeId);
        builder.HasIndex(x => x.ProjectId);
        builder.HasIndex(x => x.ExternalId);
    }
}

public class ArtifactConfiguration : IEntityTypeConfiguration<Artifact>
{
    public void Configure(EntityTypeBuilder<Artifact> builder)
    {
        builder.ToTable("artifacts");
        builder.HasKey(x => x.Id);
        builder.Property(x => x.Kind).HasConversion<string>().HasMaxLength(16);
        builder.Property(x => x.StorageState).HasConversion<string>().HasMaxLength(16);
        builder.Property(x => x.Url).HasMaxLength(2000);
        builder.Property(x => x.StorageKey).HasMaxLength(500);
        builder.Property(x => x.FileName).HasMaxLength(500);
        builder.Property(x => x.ContentType).HasMaxLength(200);
        builder.HasOne(x => x.Task).WithMany(x => x.Artifacts).HasForeignKey(x => x.TaskId);
        builder.HasOne(x => x.UploadedBy).WithMany().HasForeignKey(x => x.UploadedByUserId)
            .OnDelete(DeleteBehavior.Restrict);
    }
}

public class EffectConfiguration : IEntityTypeConfiguration<Effect>
{
    public void Configure(EntityTypeBuilder<Effect> builder)
    {
        builder.ToTable("effects");
        builder.HasKey(x => x.Id);
        builder.Property(x => x.Summary).HasMaxLength(4000).IsRequired();
        builder.HasIndex(x => x.TaskId).IsUnique();
        builder.HasOne(x => x.Task).WithOne(x => x.Effect).HasForeignKey<Effect>(x => x.TaskId);
        builder.HasOne(x => x.RecordedBy).WithMany().HasForeignKey(x => x.RecordedByUserId)
            .OnDelete(DeleteBehavior.Restrict);
    }
}

public class TaskCommentConfiguration : IEntityTypeConfiguration<TaskComment>
{
    public void Configure(EntityTypeBuilder<TaskComment> builder)
    {
        builder.ToTable("task_comments");
        builder.HasKey(x => x.Id);
        builder.Property(x => x.Body).HasMaxLength(4000).IsRequired();
        builder.HasOne(x => x.Task).WithMany(x => x.Comments).HasForeignKey(x => x.TaskId);
        builder.HasOne(x => x.Author).WithMany().HasForeignKey(x => x.AuthorUserId)
            .OnDelete(DeleteBehavior.Restrict);
    }
}

public class WorkEventConfiguration : IEntityTypeConfiguration<WorkEvent>
{
    public void Configure(EntityTypeBuilder<WorkEvent> builder)
    {
        builder.ToTable("work_events");
        builder.HasKey(x => x.Id);
        builder.Property(x => x.EventType).HasMaxLength(64).IsRequired();
        builder.Property(x => x.Summary).HasMaxLength(1000).IsRequired();
        builder.HasOne(x => x.Task).WithMany(x => x.Events).HasForeignKey(x => x.TaskId);
        builder.HasOne(x => x.Actor).WithMany().HasForeignKey(x => x.ActorUserId)
            .OnDelete(DeleteBehavior.SetNull);
        builder.HasIndex(x => new { x.TaskId, x.OccurredAt });
    }
}

public class TaskTransferRequestConfiguration : IEntityTypeConfiguration<TaskTransferRequest>
{
    public void Configure(EntityTypeBuilder<TaskTransferRequest> builder)
    {
        builder.ToTable("task_transfer_requests");
        builder.HasKey(x => x.Id);
        builder.Property(x => x.Status).HasConversion<string>().HasMaxLength(32);
        builder.Property(x => x.Reason).HasMaxLength(2000).IsRequired();
        builder.Property(x => x.SourceReviewComment).HasMaxLength(2000);
        builder.Property(x => x.TargetReviewComment).HasMaxLength(2000);
        builder.HasOne(x => x.Task).WithMany(x => x.TransferRequests).HasForeignKey(x => x.TaskId);
        builder.HasOne(x => x.Initiator).WithMany().HasForeignKey(x => x.InitiatorUserId)
            .OnDelete(DeleteBehavior.Restrict);
        builder.HasOne(x => x.FromDepartment).WithMany().HasForeignKey(x => x.FromDepartmentId)
            .OnDelete(DeleteBehavior.Restrict);
        builder.HasOne(x => x.ToDepartment).WithMany().HasForeignKey(x => x.ToDepartmentId)
            .OnDelete(DeleteBehavior.Restrict);
        builder.HasOne(x => x.TargetAssignee).WithMany().HasForeignKey(x => x.TargetAssigneeId)
            .OnDelete(DeleteBehavior.SetNull);
    }
}

public class NotificationConfiguration : IEntityTypeConfiguration<Notification>
{
    public void Configure(EntityTypeBuilder<Notification> builder)
    {
        builder.ToTable("notifications");
        builder.HasKey(x => x.Id);
        builder.Property(x => x.Title).HasMaxLength(300).IsRequired();
        builder.Property(x => x.Body).HasMaxLength(2000).IsRequired();
        builder.Property(x => x.Link).HasMaxLength(500);
        builder.Property(x => x.ActorDisplayName).HasMaxLength(200);
        builder.Property(x => x.SourceKind).HasMaxLength(32);
        builder.HasOne(x => x.User).WithMany(x => x.Notifications).HasForeignKey(x => x.UserId);
        builder.HasOne(x => x.Actor).WithMany().HasForeignKey(x => x.ActorUserId)
            .OnDelete(DeleteBehavior.SetNull);
        builder.HasOne(x => x.RelatedTask).WithMany().HasForeignKey(x => x.RelatedTaskId)
            .OnDelete(DeleteBehavior.SetNull);
        builder.HasIndex(x => new { x.UserId, x.IsRead, x.CreatedAt });
    }
}

public class SystemPolicyConfiguration : IEntityTypeConfiguration<SystemPolicy>
{
    public void Configure(EntityTypeBuilder<SystemPolicy> builder)
    {
        builder.ToTable("system_policies");
        builder.HasKey(x => x.Id);
        builder.Property(x => x.Key).HasMaxLength(100).IsRequired();
        builder.HasIndex(x => x.Key).IsUnique();
        builder.Property(x => x.Value).HasMaxLength(1000).IsRequired();
        builder.Property(x => x.Description).HasMaxLength(500);
    }
}

public class ProjectTemplateConfiguration : IEntityTypeConfiguration<ProjectTemplate>
{
    public void Configure(EntityTypeBuilder<ProjectTemplate> builder)
    {
        builder.ToTable("project_templates");
        builder.HasKey(x => x.Id);
        builder.Property(x => x.Code).HasMaxLength(64).IsRequired();
        builder.HasIndex(x => x.Code).IsUnique();
        builder.Property(x => x.Name).HasMaxLength(300).IsRequired();
        builder.Property(x => x.Description).HasMaxLength(2000);
    }
}

public class ProjectTemplateNodeConfiguration : IEntityTypeConfiguration<ProjectTemplateNode>
{
    public void Configure(EntityTypeBuilder<ProjectTemplateNode> builder)
    {
        builder.ToTable("project_template_nodes");
        builder.HasKey(x => x.Id);
        builder.Property(x => x.Title).HasMaxLength(300).IsRequired();
        builder.Property(x => x.Purpose).HasMaxLength(4000).IsRequired();
        builder.Property(x => x.DoneCriteria).HasMaxLength(4000).IsRequired();
        builder.Property(x => x.DefaultDepartmentCode).HasMaxLength(32);
        builder.HasOne(x => x.Template).WithMany(x => x.Nodes).HasForeignKey(x => x.TemplateId)
            .OnDelete(DeleteBehavior.Cascade);
        builder.HasOne(x => x.ParentNode).WithMany(x => x.Children).HasForeignKey(x => x.ParentNodeId)
            .OnDelete(DeleteBehavior.Restrict);
        builder.HasIndex(x => new { x.TemplateId, x.SortOrder });
    }
}

public class WebhookSubscriptionConfiguration : IEntityTypeConfiguration<WebhookSubscription>
{
    public void Configure(EntityTypeBuilder<WebhookSubscription> builder)
    {
        builder.ToTable("webhook_subscriptions");
        builder.HasKey(x => x.Id);
        builder.Property(x => x.Url).HasMaxLength(1000).IsRequired();
        builder.Property(x => x.Secret).HasMaxLength(200);
        builder.Property(x => x.EventsJson).HasMaxLength(2000).IsRequired();
    }
}

