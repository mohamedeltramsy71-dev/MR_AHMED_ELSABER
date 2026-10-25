using LmsPlatform.Domain.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace LmsPlatform.Infrastructure.Persistence.Configurations;

public class QuestionConfiguration : IEntityTypeConfiguration<Question>
{
    public void Configure(EntityTypeBuilder<Question> b)
    {
        b.ToTable("Questions", t =>
        {
            t.HasCheckConstraint("CK_Questions_QuestionType", "[QuestionType] IN (1,2,3)");
            t.HasCheckConstraint("CK_Questions_Points", "[Points] > 0");
        });

        b.HasKey(x => x.Id);
        b.Property(x => x.Text).HasMaxLength(2000).IsRequired();
        b.Property(x => x.QuestionType).HasConversion<byte>().IsRequired();
        b.Property(x => x.Points).HasColumnType("decimal(5,2)").HasDefaultValue(1m);
        b.Property(x => x.ImageUrl).HasMaxLength(500);
        b.Property(x => x.Explanation).HasMaxLength(1000);
        b.HasIndex(x => new { x.QuizId, x.SortOrder });

        b.HasMany(x => x.Options).WithOne(o => o.Question)
            .HasForeignKey(o => o.QuestionId).OnDelete(DeleteBehavior.Cascade);
    }
}