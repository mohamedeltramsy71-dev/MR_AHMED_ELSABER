using LmsPlatform.Domain.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace LmsPlatform.Infrastructure.Persistence.Configurations;

public class CourseReviewConfiguration : IEntityTypeConfiguration<CourseReview>
{
    public void Configure(EntityTypeBuilder<CourseReview> b)
    {
        b.ToTable("CourseReviews", t =>
        {
            t.HasCheckConstraint("CK_CourseReviews_Rating", "[Rating] BETWEEN 1 AND 5");
            t.HasCheckConstraint("CK_CourseReviews_ContentRating", "[ContentRating] IS NULL OR [ContentRating] BETWEEN 1 AND 5");
            t.HasCheckConstraint("CK_CourseReviews_ExplanationRating", "[ExplanationRating] IS NULL OR [ExplanationRating] BETWEEN 1 AND 5");
        });

        b.HasKey(x => x.Id);
        b.Property(x => x.LikedText).HasMaxLength(2000);
        b.Property(x => x.ImproveText).HasMaxLength(2000);
        b.Property(x => x.IsAnonymous).HasDefaultValue(false);
        b.Property(x => x.CreatedAt).HasDefaultValueSql("SYSUTCDATETIME()");

        b.HasIndex(x => x.EnrollmentId).IsUnique();
        b.HasIndex(x => new { x.CourseId, x.CreatedAt });

        b.HasOne(x => x.Course).WithMany()
            .HasForeignKey(x => x.CourseId).OnDelete(DeleteBehavior.Restrict);

        b.HasOne(x => x.Student).WithMany()
            .HasForeignKey(x => x.StudentId).OnDelete(DeleteBehavior.Restrict);
    }
}