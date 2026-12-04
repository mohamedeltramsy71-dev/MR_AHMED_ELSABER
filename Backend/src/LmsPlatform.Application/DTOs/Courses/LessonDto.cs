using LmsPlatform.Domain.Enums;

namespace LmsPlatform.Application.DTOs.Courses;

public class LessonDto
{
    public int Id { get; set; }
    public string Title { get; set; } = null!;
    public LessonType LessonType { get; set; }
    public string? ContentUrl { get; set; }
    public string? TextContent { get; set; }
    public int? DurationSeconds { get; set; }
    public int SortOrder { get; set; }

    // للدروس من نوع Video: "youtube" | "vimeo" | "drive" (null لو الرابط قديم أو غير معروف)
    public string? VideoProvider { get; set; }
    public string? VideoId { get; set; }
    public string? EmbedUrl { get; set; }
}