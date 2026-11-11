using LmsPlatform.Domain.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace LmsPlatform.Infrastructure.Persistence.Configurations;

public class ChatMessageConfiguration : IEntityTypeConfiguration<ChatMessage>
{
    public void Configure(EntityTypeBuilder<ChatMessage> b)
    {
        b.ToTable("ChatMessages");
        b.HasKey(x => x.Id);
        b.Property(x => x.Content).HasMaxLength(4000).IsRequired();
        b.Property(x => x.AttachmentUrl).HasMaxLength(500);
        b.Property(x => x.AttachmentName).HasMaxLength(260);
        b.Property(x => x.IsRead).HasDefaultValue(false);
        b.Property(x => x.SentAt).HasDefaultValueSql("SYSUTCDATETIME()");

        b.HasIndex(x => new { x.ConversationId, x.SentAt })
            .IsDescending(false, true);

        b.HasOne(x => x.Sender).WithMany()
            .HasForeignKey(x => x.SenderId).OnDelete(DeleteBehavior.Restrict);
    }
}