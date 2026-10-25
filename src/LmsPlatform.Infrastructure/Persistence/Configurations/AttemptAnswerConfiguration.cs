using LmsPlatform.Domain.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace LmsPlatform.Infrastructure.Persistence.Configurations;

public class AttemptAnswerConfiguration : IEntityTypeConfiguration<AttemptAnswer>
{
    public void Configure(EntityTypeBuilder<AttemptAnswer> b)
    {
        b.ToTable("AttemptAnswers");
        b.HasKey(x => x.Id);
        b.HasIndex(x => new { x.AttemptId, x.QuestionId, x.OptionId }).IsUnique();

        b.HasOne(x => x.Question).WithMany()
            .HasForeignKey(x => x.QuestionId).OnDelete(DeleteBehavior.Restrict);

        b.HasOne(x => x.Option).WithMany()
            .HasForeignKey(x => x.OptionId).OnDelete(DeleteBehavior.Restrict);
    }
}