using EnterpriseManagement.Domain.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace EnterpriseManagement.Persistence.Configurations.Auth;

public sealed class RoleConfiguration : IEntityTypeConfiguration<Role>
{
    public void Configure(EntityTypeBuilder<Role> builder)
    {
        builder.ToTable("Roles");

        builder.HasKey(r => r.Id);

        builder.Property(r => r.Id)
            .HasColumnName("RoleId")
            .UseIdentityColumn();

        builder.Property(r => r.Name)
            .HasMaxLength(100)
            .IsRequired();

        builder.Property(r => r.NormalizedName)
            .HasMaxLength(100)
            .IsRequired();

        builder.Property(r => r.Description)
            .HasMaxLength(256);

        builder.Property(r => r.CreatedDate)
            .IsRequired();

        builder.Property(r => r.CreatedBy)
            .HasMaxLength(256);

        builder.Property(r => r.ModifiedBy)
            .HasMaxLength(256);

        builder.Property(r => r.IsDeleted)
            .IsRequired()
            .HasDefaultValue(false);

        builder.Property(r => r.DeletedBy)
            .HasMaxLength(256);

        builder.HasIndex(r => r.NormalizedName)
            .IsUnique()
            .HasDatabaseName("UQ_Roles_NormalizedName")
            .HasFilter("[IsDeleted] = 0");
    }
}
