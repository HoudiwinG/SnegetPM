using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using Pm.Domain.Entities;

namespace Pm.Infrastructure.Persistence.Configurations;

public class AccessRoleConfiguration : IEntityTypeConfiguration<AccessRole>
{
    public void Configure(EntityTypeBuilder<AccessRole> builder)
    {
        builder.ToTable("access_roles");
        builder.HasKey(x => x.Id);
        builder.Property(x => x.Code).HasMaxLength(64).IsRequired();
        builder.HasIndex(x => x.Code).IsUnique();
        builder.Property(x => x.Name).HasMaxLength(200).IsRequired();
        builder.Property(x => x.Description).HasMaxLength(1000);
        builder.Property(x => x.BuiltInSystemRole).HasConversion<string>().HasMaxLength(32);
    }
}

public class PermissionDefinitionConfiguration : IEntityTypeConfiguration<PermissionDefinition>
{
    public void Configure(EntityTypeBuilder<PermissionDefinition> builder)
    {
        builder.ToTable("permissions");
        builder.HasKey(x => x.Id);
        builder.Property(x => x.Key).HasMaxLength(64).IsRequired();
        builder.HasIndex(x => x.Key).IsUnique();
        builder.Property(x => x.Group).HasMaxLength(64).IsRequired();
        builder.Property(x => x.Name).HasMaxLength(200).IsRequired();
        builder.Property(x => x.Description).HasMaxLength(500);
    }
}

public class AccessRolePermissionConfiguration : IEntityTypeConfiguration<AccessRolePermission>
{
    public void Configure(EntityTypeBuilder<AccessRolePermission> builder)
    {
        builder.ToTable("access_role_permissions");
        builder.HasKey(x => new { x.AccessRoleId, x.PermissionId });
        builder.HasOne(x => x.AccessRole).WithMany(x => x.Permissions).HasForeignKey(x => x.AccessRoleId)
            .OnDelete(DeleteBehavior.Cascade);
        builder.HasOne(x => x.Permission).WithMany(x => x.RolePermissions).HasForeignKey(x => x.PermissionId)
            .OnDelete(DeleteBehavior.Cascade);
    }
}

public class UserAccessRoleConfiguration : IEntityTypeConfiguration<UserAccessRole>
{
    public void Configure(EntityTypeBuilder<UserAccessRole> builder)
    {
        builder.ToTable("user_access_roles");
        builder.HasKey(x => x.Id);
        builder.Property(x => x.Basis).HasMaxLength(500);
        builder.HasOne(x => x.User).WithMany(x => x.AccessRoles).HasForeignKey(x => x.UserId);
        builder.HasOne(x => x.AccessRole).WithMany(x => x.UserAssignments).HasForeignKey(x => x.AccessRoleId);
        builder.HasOne(x => x.ScopeDepartment).WithMany().HasForeignKey(x => x.ScopeDepartmentId);
        builder.HasOne(x => x.GrantedBy).WithMany().HasForeignKey(x => x.GrantedByUserId)
            .OnDelete(DeleteBehavior.SetNull);
        builder.HasIndex(x => new { x.UserId, x.AccessRoleId, x.ScopeDepartmentId });
    }
}
