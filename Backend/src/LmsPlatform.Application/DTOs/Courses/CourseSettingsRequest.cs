namespace LmsPlatform.Application.DTOs.Courses;

public class CourseSettingsRequest
{
    public bool CertificateEnabled { get; set; }
    public bool ReviewRequiredForCertificate { get; set; }
}