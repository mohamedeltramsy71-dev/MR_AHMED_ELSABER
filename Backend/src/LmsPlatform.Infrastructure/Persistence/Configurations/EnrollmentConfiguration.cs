using LmsPlatform.Domain.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace LmsPlatform.Infrastructure.Persistence.Configurations;

public class EnrollmentConfiguration : IEntityTypeConfiguration<Enrollment>
{
    public void Configure(EntityTypeBuilder<Enrollment> b)
    {
        b.ToTable("Enrollments", t =>
            t.HasCheckConstraint("CK_Enrollments_Progress", "[ProgressPercent] BETWEEN 0 AND 100"));

        b.HasKey(x => x.Id);
        b.Property(x => x.EnrolledAt).HasDefaultValueSql("SYSUTCDATETIME()");
        b.Property(x => x.ProgressPercent).HasColumnType("decimal(5,2)").HasDefaultValue(0m);

        b.HasIndex(x => new { x.StudentId, x.CourseId }).IsUnique();
        b.HasIndex(x => x.CourseId);

        b.HasOne(x => x.Student).WithMany(u => u.Enrollments)
            .HasForeignKey(x => x.StudentId).OnDelete(DeleteBehavior.Restrict);

        b.HasOne(x => x.Course).WithMany(c => c.Enrollments)
            .HasForeignKey(x => x.CourseId).OnDelete(DeleteBehavior.Restrict);

        b.HasMany(x => x.LessonProgresses).WithOne(p => p.Enrollment)
            .HasForeignKey(p => p.EnrollmentId).OnDelete(DeleteBehavior.Cascade);

        b.HasOne(x => x.Certificate).WithOne(c => c.Enrollment)
            .HasForeignKey<Certificate>(c => c.EnrollmentId).OnDelete(DeleteBehavior.Restrict);

        b.HasOne(x => x.Review).WithOne(r => r.Enrollment)
            .HasForeignKey<CourseReview>(r => r.EnrollmentId).OnDelete(DeleteBehavior.Restrict);
    }
}