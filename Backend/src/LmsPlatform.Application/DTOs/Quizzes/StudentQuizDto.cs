using LmsPlatform.Domain.Enums;

namespace LmsPlatform.Application.DTOs.Quizzes;

public class StudentQuizDto
{
    public int Id { get; set; }
    public int CourseId { get; set; }
    public string Title { get; set; } = null!;
    public string? Description { get; set; }
    public byte PassingPercent { get; set; }
    public int? TimeLimitMinutes { get; set; }
    public int? MaxAttempts { get; set; }
    public int AttemptsUsed { get; set; }
    public int? AttemptsLeft { get; set; }
    public int QuestionsCount { get; set; }
    public decimal TotalPoints { get; set; }
    public decimal? BestPercent { get; set; }
    public bool IsPassed { get; set; }
    public int? OpenAttemptId { get; set; }
    public DateTime? OpenAttemptEndsAt { get; set; }
}

public class StartAttemptResponse
{
    public int AttemptId { get; set; }
    public int QuizId { get; set; }
    public string Title { get; set; } = null!;
    public DateTime StartedAt { get; set; }
    public DateTime? EndsAt { get; set; }
    public int? TimeLimitMinutes { get; set; }
    public List<StudentQuestionDto> Questions { get; set; } = new();
}

/// نسخة الطالب: لا يوجد isCorrect ولا شرح قبل التسليم
public class StudentQuestionDto
{
    public int Id { get; set; }
    public string Text { get; set; } = null!;
    public QuestionType QuestionType { get; set; }
    public decimal Points { get; set; }
    public string? ImageUrl { get; set; }
    public List<StudentOptionDto> Options { get; set; } = new();
}

public class StudentOptionDto
{
    public int Id { get; set; }
    public string Text { get; set; } = null!;
}