using LmsPlatform.Domain.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace LmsPlatform.Infrastructure.Persistence.Configurations;

public class SectionConfiguration : IEntityTypeConfiguration<Section>
{
    public void Configure(EntityTypeBuilder<Section> b)
    {
        b.ToTable("Sections");
        b.HasKey(x => x.Id);
        b.Property(x => x.Title).HasMaxLength(200).IsRequired();
        b.HasIndex(x => new { x.CourseId, x.SortOrder });

        b.HasMany(x => x.Lessons).WithOne(l => l.Section)
            .HasForeignKey(l => l.SectionId).OnDelete(DeleteBehavior.Cascade);

        // NO ACTION: التطبيق يصفّر SectionId قبل حذف القسم
        b.HasMany(x => x.Quizzes).WithOne(q => q.Section)
            .HasForeignKey(q => q.SectionId).OnDelete(DeleteBehavior.NoAction);
    }
}