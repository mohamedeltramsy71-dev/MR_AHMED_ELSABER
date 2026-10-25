using LmsPlatform.Domain.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace LmsPlatform.Infrastructure.Persistence.Configurations;

public class LevelConfiguration : IEntityTypeConfiguration<Level>
{
    public void Configure(EntityTypeBuilder<Level> b)
    {
        b.ToTable("Levels");
        b.HasKey(x => x.Id);
        b.Property(x => x.Name).HasMaxLength(100).IsRequired();
        b.HasIndex(x => x.Name).IsUnique();
        b.Property(x => x.IsActive).HasDefaultValue(true);

        b.HasMany(x => x.Students).WithOne(u => u.Level)
            .HasForeignKey(u => u.LevelId).OnDelete(DeleteBehavior.Restrict);

        b.HasMany(x => x.Courses).WithOne(c => c.Level)
            .HasForeignKey(c => c.LevelId).OnDelete(DeleteBehavior.Restrict);
    }
}