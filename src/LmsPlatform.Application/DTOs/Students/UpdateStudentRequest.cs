namespace LmsPlatform.Application.DTOs.Students;

public class UpdateStudentRequest
{
    public string FullName { get; set; } = "";
    public string Email { get; set; } = "";
    public string? Phone { get; set; }
}