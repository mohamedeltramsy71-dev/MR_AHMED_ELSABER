using LmsPlatform.Domain.Enums;

namespace LmsPlatform.Application.DTOs.Certificates;

public class CertificateDto
{
    public int Id { get; set; }
    public int CourseId { get; set; }
    public string CourseTitle { get; set; } = null!;
    public string CertificateNumber { get; set; } = null!;
    public CertificateStatus Status { get; set; }
    public DateTime IssuedAt { get; set; }
    public DateTime? ClaimedAt { get; set; }

    /// المدرس اشترط التقييم قبل الاستلام ولم يُقدَّم بعد
    public bool NeedsReview { get; set; }
    public bool CanClaim { get; set; }
}

public class TeacherCertificateDto
{
    public int Id { get; set; }
    public int StudentId { get; set; }
    public string StudentName { get; set; } = null!;
    public int CourseId { get; set; }
    public string CourseTitle { get; set; } = null!;
    public string CertificateNumber { get; set; } = null!;
    public CertificateStatus Status { get; set; }
    public DateTime IssuedAt { get; set; }
    public DateTime? ClaimedAt { get; set; }
}

public class VerifyCertificateDto
{
    public bool IsValid { get; set; } = true;
    public string CertificateNumber { get; set; } = null!;
    public string StudentName { get; set; } = null!;
    public string CourseTitle { get; set; } = null!;
    public DateTime IssuedAt { get; set; }
    public DateTime? ClaimedAt { get; set; }
}

public class CertificateFilter
{
    public int? CourseId { get; set; }
    public int? StudentId { get; set; }
    public CertificateStatus? Status { get; set; }

    /// تواريخ الإصدار (من بداية يوم From إلى نهاية يوم To)
    public DateTime? From { get; set; }
    public DateTime? To { get; set; }

    public int Page { get; set; } = 1;
    public int PageSize { get; set; } = 20;
}