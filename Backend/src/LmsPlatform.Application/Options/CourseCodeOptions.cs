namespace LmsPlatform.Application.Options;

public class CourseCodeOptions
{
    public const string SectionName = "CourseCode";

    public int MaxFailedAttempts { get; set; } = 5;
    public int LockMinutes { get; set; } = 10;
}