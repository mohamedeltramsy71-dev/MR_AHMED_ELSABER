using LmsPlatform.Domain.Enums;

namespace LmsPlatform.Application.DTOs.StudentCourses;

public class LearnDto
{
    public int CourseId { get; set; }
    public string Title { get; set; } = null!;
    public decimal ProgressPercent { get; set; }
    public int? ResumeLessonId { get; set; }
    public List<LearnSectionDto> Sections { get; set; } = new();
    public List<LearnQuizDto> GeneralQuizzes { get; set; } = new();
}

public class LearnSectionDto
{
    public int Id { get; set; }
    public string Title { get; set; } = null!;
    public List<LearnLessonDto> Lessons { get; set; } = new();
    public List<LearnQuizDto> Quizzes { get; set; } = new();
}

public class LearnLessonDto
{
    public int Id { get; set; }
    public string Title { get; set; } = null!;
    public LessonType LessonType { get; set; }
    public string? ContentUrl { get; set; }
    public string? TextContent { get; set; }
    public int? DurationSeconds { get; set; }
    public bool IsCompleted { get; set; }
    public int LastPositionSeconds { get; set; }

    // للدروس من نوع Video: "youtube" | "vimeo" | "drive" (null لو الرابط قديم أو غير معروف)
    public string? VideoProvider { get; set; }
    public string? VideoId { get; set; }
    public string? EmbedUrl { get; set; }
}

public class LearnQuizDto
{
    public int Id { get; set; }
    public string Title { get; set; } = null!;
    public bool IsPassed { get; set; }
    public int? AttemptsLeft { get; set; }
}