using LmsPlatform.Domain.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace LmsPlatform.Infrastructure.Persistence.Configurations;

public class CourseConfiguration : IEntityTypeConfiguration<Course>
{
    public void Configure(EntityTypeBuilder<Course> b)
    {
        b.ToTable("Courses", t =>
            t.HasCheckConstraint("CK_Courses_AccessCode", "LEN([AccessCode]) = 8"));

        b.HasKey(x => x.Id);
        b.Property(x => x.Title).HasMaxLength(200).IsRequired();
        b.Property(x => x.ShortDescription).HasMaxLength(500);
        b.Property(x => x.ThumbnailUrl).HasMaxLength(500);
        b.Property(x => x.AccessCode).HasMaxLength(12).IsRequired();
        b.Property(x => x.IsPublished).HasDefaultValue(false);
        b.Property(x => x.CertificateEnabled).HasDefaultValue(true);
        b.Property(x => x.ReviewRequiredForCertificate).HasDefaultValue(false);
        b.Property(x => x.SortOrder).HasDefaultValue(0);
        b.Property(x => x.IsDeleted).HasDefaultValue(false);

        b.HasIndex(x => x.AccessCode).IsUnique();
        b.HasIndex(x => new { x.LevelId, x.IsPublished }).HasFilter("[IsDeleted] = 0");

        b.HasOne(x => x.Teacher).WithMany()
            .HasForeignKey(x => x.TeacherId).OnDelete(DeleteBehavior.Restrict);

        b.HasMany(x => x.Sections).WithOne(s => s.Course)
            .HasForeignKey(s => s.CourseId).OnDelete(DeleteBehavior.Cascade);

        b.HasMany(x => x.Quizzes).WithOne(q => q.Course)
            .HasForeignKey(q => q.CourseId).OnDelete(DeleteBehavior.Cascade);
    }
}