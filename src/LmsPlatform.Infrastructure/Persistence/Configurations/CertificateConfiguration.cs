using LmsPlatform.Domain.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace LmsPlatform.Infrastructure.Persistence.Configurations;

public class CertificateConfiguration : IEntityTypeConfiguration<Certificate>
{
    public void Configure(EntityTypeBuilder<Certificate> b)
    {
        b.ToTable("Certificates", t =>
            t.HasCheckConstraint("CK_Certificates_Status", "[Status] IN (1,2)"));

        b.HasKey(x => x.Id);
        b.Property(x => x.CertificateNumber).HasMaxLength(30).IsRequired();
        b.Property(x => x.Status).HasConversion<byte>().IsRequired();
        b.Property(x => x.IssuedAt).HasDefaultValueSql("SYSUTCDATETIME()");

        b.HasIndex(x => x.EnrollmentId).IsUnique();
        b.HasIndex(x => x.CertificateNumber).IsUnique();
        b.HasIndex(x => new { x.CourseId, x.Status });

        b.HasOne(x => x.Student).WithMany()
            .HasForeignKey(x => x.StudentId).OnDelete(DeleteBehavior.Restrict);

        b.HasOne(x => x.Course).WithMany()
            .HasForeignKey(x => x.CourseId).OnDelete(DeleteBehavior.Restrict);
    }
}