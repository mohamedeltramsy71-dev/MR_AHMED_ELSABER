using LmsPlatform.Domain.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace LmsPlatform.Infrastructure.Persistence.Configurations;

public class EmailOutboxConfiguration : IEntityTypeConfiguration<EmailOutbox>
{
    public void Configure(EntityTypeBuilder<EmailOutbox> b)
    {
        b.ToTable("EmailOutbox", t =>
            t.HasCheckConstraint("CK_EmailOutbox_Status", "[Status] IN (0,1,2)"));

        b.HasKey(x => x.Id);
        b.Property(x => x.ToEmail).HasMaxLength(256).IsRequired();
        b.Property(x => x.Subject).HasMaxLength(300).IsRequired();
        b.Property(x => x.BodyHtml).IsRequired();
        b.Property(x => x.Status).HasConversion<byte>().HasDefaultValue(Domain.Enums.EmailStatus.Pending);
        b.Property(x => x.Attempts).HasDefaultValue(0);
        b.Property(x => x.LastError).HasMaxLength(1000);
        b.Property(x => x.CreatedAt).HasDefaultValueSql("SYSUTCDATETIME()");

        b.HasIndex(x => new { x.Status, x.NextAttemptAt });
    }
}