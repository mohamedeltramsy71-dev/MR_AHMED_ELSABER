using LmsPlatform.Domain.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace LmsPlatform.Infrastructure.Persistence.Configurations;

public class NoteRequestConfiguration : IEntityTypeConfiguration<NoteRequest>
{
    public void Configure(EntityTypeBuilder<NoteRequest> b)
    {
        b.ToTable("NoteRequests", t =>
            t.HasCheckConstraint("CK_NoteRequests_Status", "[Status] IN (1,2,3)"));

        b.HasKey(x => x.Id);
        b.Property(x => x.Message).HasMaxLength(1000);
        b.Property(x => x.TeacherReply).HasMaxLength(1000);
        b.Property(x => x.Status).HasConversion<byte>()
            .HasDefaultValue(Domain.Enums.NoteStatus.Pending)
            .HasSentinel((Domain.Enums.NoteStatus)0);
        b.Property(x => x.RequestedAt).HasDefaultValueSql("SYSUTCDATETIME()");

        b.HasIndex(x => new { x.Status, x.RequestedAt });
        b.HasIndex(x => new { x.StudentId, x.CourseId })
            .IsUnique()
            .HasDatabaseName("UX_NoteRequests_OnePending")
            .HasFilter("[Status] = 1");

        b.HasOne(x => x.Student).WithMany()
            .HasForeignKey(x => x.StudentId).OnDelete(DeleteBehavior.Restrict);

        b.HasOne(x => x.Course).WithMany()
            .HasForeignKey(x => x.CourseId).OnDelete(DeleteBehavior.Restrict);

        b.HasOne(x => x.ProcessedByUser).WithMany()
            .HasForeignKey(x => x.ProcessedByUserId).OnDelete(DeleteBehavior.Restrict);

        b.HasMany(x => x.Files).WithOne(f => f.NoteRequest)
            .HasForeignKey(f => f.NoteRequestId).OnDelete(DeleteBehavior.Cascade);
    }
}