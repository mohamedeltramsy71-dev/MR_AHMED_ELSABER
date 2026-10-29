using LmsPlatform.Domain.Enums;

namespace LmsPlatform.Application.DTOs.StudentCourses;

/// عناوين فقط: لا كود دخول ولا روابط محتوى
public class StudentCourseDetailsDto
{
    public int Id { get; set; }
    public string Title { get; set; } = null!;
    public string? ShortDescription { get; set; }
    public string? Description { get; set; }
    public string? ThumbnailUrl { get; set; }
    public int LevelId { get; set; }
    public string LevelName { get; set; } = null!;
    public int LessonsCount { get; set; }
    public int QuizzesCount { get; set; }
    public bool IsEnrolled { get; set; }
    public decimal? ProgressPercent { get; set; }
    public List<StudentSectionOutlineDto> Sections { get; set; } = new();
    public List<StudentQuizOutlineDto> GeneralQuizzes { get; set; } = new();
}

public class StudentSectionOutlineDto
{
    public int Id { get; set; }
    public string Title { get; set; } = null!;
    public List<StudentLessonOutlineDto> Lessons { get; set; } = new();
    public List<StudentQuizOutlineDto> Quizzes { get; set; } = new();
}

public class StudentLessonOutlineDto
{
    public int Id { get; set; }
    public string Title { get; set; } = null!;
    public LessonType LessonType { get; set; }
    public int? DurationSeconds { get; set; }
}

public class StudentQuizOutlineDto
{
    public int Id { get; set; }
    public string Title { get; set; } = null!;
}