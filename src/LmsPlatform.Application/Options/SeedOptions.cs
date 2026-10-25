namespace LmsPlatform.Application.Options;

public class SeedOptions
{
    public const string SectionName = "Seed";

    public string TeacherFullName { get; set; } = null!;
    public string TeacherUserName { get; set; } = null!;
    public string TeacherEmail { get; set; } = null!;
    public string TeacherPassword { get; set; } = null!;
}