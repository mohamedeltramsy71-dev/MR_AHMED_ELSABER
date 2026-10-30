namespace LmsPlatform.Application.DTOs.Certificates;

public record CertificateData(
    string PlatformName,
    string StudentName,
    string CourseTitle,
    string TeacherName,
    string CertificateNumber,
    DateTime IssuedAt,
    string VerifyUrl);