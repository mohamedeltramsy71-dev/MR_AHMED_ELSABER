using LmsPlatform.Domain.Enums;

namespace LmsPlatform.Application.DTOs.Courses;

public class CourseStudentDto
{
    public int StudentId { get; set; }
    public string FullName { get; set; } = null!;
    public string UserName { get; set; } = null!;
    public DateTime EnrolledAt { get; set; }
    public decimal ProgressPercent { get; set; }
    public DateTime? CompletedAt { get; set; }
    public CertificateStatus? CertificateStatus { get; set; }
}