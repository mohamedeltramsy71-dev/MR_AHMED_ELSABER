using LmsPlatform.Domain.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace LmsPlatform.Infrastructure.Persistence.Configurations;

public class QuizConfiguration : IEntityTypeConfiguration<Quiz>
{
    public void Configure(EntityTypeBuilder<Quiz> b)
    {
        b.ToTable("Quizzes", t =>
        {
            t.HasCheckConstraint("CK_Quizzes_PassingPercent", "[PassingPercent] BETWEEN 1 AND 100");
            t.HasCheckConstraint("CK_Quizzes_TimeLimit", "[TimeLimitMinutes] IS NULL OR [TimeLimitMinutes] > 0");
            t.HasCheckConstraint("CK_Quizzes_MaxAttempts", "[MaxAttempts] IS NULL OR [MaxAttempts] > 0");
        });

        b.HasKey(x => x.Id);
        b.Property(x => x.Title).HasMaxLength(200).IsRequired();
        b.Property(x => x.Description).HasMaxLength(1000);
        b.Property(x => x.PassingPercent).HasDefaultValue((byte)60);
        b.Property(x => x.ShuffleQuestions).HasDefaultValue(false);
        b.Property(x => x.ShowCorrectAnswers).HasDefaultValue(true);
        b.Property(x => x.IsRequiredForCertificate).HasDefaultValue(true);
        b.Property(x => x.IsPublished).HasDefaultValue(false);
        b.Property(x => x.SortOrder).HasDefaultValue(0);
        b.Property(x => x.CreatedAt).HasDefaultValueSql("SYSUTCDATETIME()");
        b.HasIndex(x => x.CourseId);

        b.HasMany(x => x.Questions).WithOne(q => q.Quiz)
            .HasForeignKey(q => q.QuizId).OnDelete(DeleteBehavior.Cascade);

        b.HasMany(x => x.Attempts).WithOne(a => a.Quiz)
            .HasForeignKey(a => a.QuizId).OnDelete(DeleteBehavior.Restrict);
    }
}