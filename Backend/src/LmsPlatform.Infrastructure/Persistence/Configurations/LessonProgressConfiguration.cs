using LmsPlatform.Domain.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace LmsPlatform.Infrastructure.Persistence.Configurations;

public class LessonProgressConfiguration : IEntityTypeConfiguration<LessonProgress>
{
    public void Configure(EntityTypeBuilder<LessonProgress> b)
    {
        b.ToTable("LessonProgress");
        b.HasKey(x => x.Id);
        b.Property(x => x.IsCompleted).HasDefaultValue(false);
        b.Property(x => x.LastPositionSeconds).HasDefaultValue(0);
        b.HasIndex(x => new { x.EnrollmentId, x.LessonId }).IsUnique();

        b.HasOne(x => x.Lesson).WithMany()
            .HasForeignKey(x => x.LessonId).OnDelete(DeleteBehavior.Cascade);
    }
}