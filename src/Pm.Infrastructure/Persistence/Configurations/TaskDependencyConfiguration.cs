using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using Pm.Domain.Entities;

namespace Pm.Infrastructure.Persistence.Configurations;

public class TaskDependencyConfiguration : IEntityTypeConfiguration<TaskDependency>
{
    public void Configure(EntityTypeBuilder<TaskDependency> builder)
    {
        builder.ToTable("task_dependencies");
        builder.HasKey(x => x.Id);
        builder.Property(x => x.Type).HasConversion<string>().HasMaxLength(16);

        builder.HasOne(x => x.Project).WithMany().HasForeignKey(x => x.ProjectId)
            .OnDelete(DeleteBehavior.Cascade);
        builder.HasOne(x => x.PredecessorTask).WithMany().HasForeignKey(x => x.PredecessorTaskId)
            .OnDelete(DeleteBehavior.Cascade);
        builder.HasOne(x => x.SuccessorTask).WithMany().HasForeignKey(x => x.SuccessorTaskId)
            .OnDelete(DeleteBehavior.Cascade);

        builder.HasIndex(x => new { x.PredecessorTaskId, x.SuccessorTaskId }).IsUnique();
        builder.HasIndex(x => x.ProjectId);
    }
}
