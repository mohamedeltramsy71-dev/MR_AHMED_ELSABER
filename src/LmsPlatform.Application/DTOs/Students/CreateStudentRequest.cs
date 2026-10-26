namespace LmsPlatform.Application.DTOs.Students;

public class CreateStudentRequest
{
    public string FullName { get; set; } = "";
    public string UserName { get; set; } = "";
    public string Email { get; set; } = "";
    public string? Phone { get; set; }
    public string Password { get; set; } = "";
    public int LevelId { get; set; }
    public bool SendWelcomeEmail { get; set; }
}