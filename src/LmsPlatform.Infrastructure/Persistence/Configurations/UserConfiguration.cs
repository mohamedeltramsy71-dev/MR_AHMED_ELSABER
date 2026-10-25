using LmsPlatform.Domain.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace LmsPlatform.Infrastructure.Persistence.Configurations;

public class UserConfiguration : IEntityTypeConfiguration<User>
{
    public void Configure(EntityTypeBuilder<User> b)
    {
        b.ToTable("Users", t =>
            t.HasCheckConstraint("CK_Users_StudentLevel", "[Role] = 1 OR [LevelId] IS NOT NULL"));

        b.HasKey(x => x.Id);
        b.Property(x => x.FullName).HasMaxLength(150).IsRequired();
        b.Property(x => x.UserName).HasMaxLength(50).IsRequired();
        b.Property(x => x.Email).HasMaxLength(256).IsRequired();
        b.Property(x => x.PasswordHash).HasMaxLength(500).IsRequired();
        b.Property(x => x.Role).HasConversion<byte>().IsRequired();
        b.Property(x => x.Phone).HasMaxLength(20);
        b.Property(x => x.AvatarUrl).HasMaxLength(500);
        b.Property(x => x.IsActive).HasDefaultValue(true);
        b.Property(x => x.MustChangePassword).HasDefaultValue(true);
        b.Property(x => x.IsDeleted).HasDefaultValue(false);

        b.HasIndex(x => x.UserName).IsUnique();
        b.HasIndex(x => x.Email);
        b.HasIndex(x => new { x.Role, x.LevelId }).HasFilter("[IsDeleted] = 0");

        b.HasOne(x => x.CreatedByUser).WithMany()
            .HasForeignKey(x => x.CreatedByUserId).OnDelete(DeleteBehavior.Restrict);
    }
}