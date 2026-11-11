using LmsPlatform.Domain.Enums;

namespace LmsPlatform.Domain.Entities;

public class Certificate
{
    public int Id { get; set; }
    public int EnrollmentId { get; set; }
    public int StudentId { get; set; }
    public int CourseId { get; set; }
    public string CertificateNumber { get; set; } = null!;
    public CertificateStatus Status { get; set; } = CertificateStatus.Available;
    public DateTime IssuedAt { get; set; }
    public DateTime? ClaimedAt { get; set; }

    public Enrollment Enrollment { get; set; } = null!;
    public User Student { get; set; } = null!;
    public Course Course { get; set; } = null!;
}