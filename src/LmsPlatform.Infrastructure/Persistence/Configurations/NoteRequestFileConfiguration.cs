using LmsPlatform.Domain.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace LmsPlatform.Infrastructure.Persistence.Configurations;

public class NoteRequestFileConfiguration : IEntityTypeConfiguration<NoteRequestFile>
{
    public void Configure(EntityTypeBuilder<NoteRequestFile> b)
    {
        b.ToTable("NoteRequestFiles");
        b.HasKey(x => x.Id);
        b.Property(x => x.FileName).HasMaxLength(260).IsRequired();
        b.Property(x => x.FilePath).HasMaxLength(500).IsRequired();
        b.Property(x => x.ContentType).HasMaxLength(100).IsRequired();
        b.Property(x => x.UploadedAt).HasDefaultValueSql("SYSUTCDATETIME()");
    }
}