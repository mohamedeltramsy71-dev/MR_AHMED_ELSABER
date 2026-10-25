using LmsPlatform.Domain.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace LmsPlatform.Infrastructure.Persistence.Configurations;

public class LessonConfiguration : IEntityTypeConfiguration<Lesson>
{
    public void Configure(EntityTypeBuilder<Lesson> b)
    {
        b.ToTable("Lessons", t =>
            t.HasCheckConstraint("CK_Lessons_LessonType", "[LessonType] IN (1,2,3)"));

        b.HasKey(x => x.Id);
        b.Property(x => x.Title).HasMaxLength(200).IsRequired();
        b.Property(x => x.LessonType).HasConversion<byte>().IsRequired();
        b.Property(x => x.ContentUrl).HasMaxLength(500);
        b.HasIndex(x => new { x.SectionId, x.SortOrder });
    }
}