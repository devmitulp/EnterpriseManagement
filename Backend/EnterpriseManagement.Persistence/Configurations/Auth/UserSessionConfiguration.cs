using EnterpriseManagement.Domain.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace EnterpriseManagement.Persistence.Configurations.Auth;

public sealed class UserSessionConfiguration : IEntityTypeConfiguration<UserSession>
{
    public void Configure(EntityTypeBuilder<UserSession> builder)
    {
        builder.ToTable("UserSessions");

        builder.HasKey(s => s.Id);

        builder.Property(s => s.Id)
            .HasColumnName("UserSessionId")
            .UseIdentityColumn();

        builder.Property(s => s.SessionTokenHash)
            .HasMaxLength(64)
            .IsRequired();

        builder.Property(s => s.AccessToken)
            .IsRequired();

        builder.Property(s => s.AccessTokenExpiresAtUtc)
            .IsRequired();

        builder.Property(s => s.RefreshToken)
            .HasMaxLength(512)
            .IsRequired();

        builder.Property(s => s.ExpiresAtUtc)
            .IsRequired();

        builder.Property(s => s.CreatedAtUtc)
            .IsRequired();

        builder.Property(s => s.LastAccessedAtUtc)
            .IsRequired();

        builder.Property(s => s.CreatedByIp)
            .HasMaxLength(45);

        builder.Property(s => s.UserAgent)
            .HasMaxLength(512);

        builder.Property(s => s.RevokedReason)
            .HasMaxLength(200);

        builder.HasIndex(s => s.SessionTokenHash)
            .IsUnique()
            .HasDatabaseName("UQ_UserSessions_SessionTokenHash");

        builder.HasIndex(s => s.UserId)
            .HasDatabaseName("IX_UserSessions_UserId");

        builder.HasIndex(s => s.RefreshTokenId)
            .HasDatabaseName("IX_UserSessions_RefreshTokenId");

        builder.HasIndex(s => s.ExpiresAtUtc)
            .HasDatabaseName("IX_UserSessions_ExpiresAtUtc");

        builder.HasOne(s => s.User)
            .WithMany(u => u.UserSessions)
            .HasForeignKey(s => s.UserId)
            .OnDelete(DeleteBehavior.Restrict);

        builder.HasOne(s => s.RefreshTokenNavigation)
            .WithMany()
            .HasForeignKey(s => s.RefreshTokenId)
            .OnDelete(DeleteBehavior.Restrict);

        builder.HasQueryFilter(s => !s.User.IsDeleted);
    }
}
