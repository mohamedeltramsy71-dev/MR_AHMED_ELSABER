using LmsPlatform.Domain.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace LmsPlatform.Infrastructure.Persistence.Configurations;

public class QuizAttemptConfiguration : IEntityTypeConfiguration<QuizAttempt>
{
    public void Configure(EntityTypeBuilder<QuizAttempt> b)
    {
        b.ToTable("QuizAttempts");
        b.HasKey(x => x.Id);
        b.Property(x => x.StartedAt).HasDefaultValueSql("SYSUTCDATETIME()");
        b.Property(x => x.Score).HasColumnType("decimal(7,2)");
        b.Property(x => x.TotalPoints).HasColumnType("decimal(7,2)");
        b.Property(x => x.Percent).HasColumnType("decimal(5,2)");
        b.HasIndex(x => new { x.QuizId, x.StudentId });

        b.HasOne(x => x.Student).WithMany()
            .HasForeignKey(x => x.StudentId).OnDelete(DeleteBehavior.Restrict);

        b.HasMany(x => x.Answers).WithOne(a => a.Attempt)
            .HasForeignKey(a => a.AttemptId).OnDelete(DeleteBehavior.Cascade);
    }
}