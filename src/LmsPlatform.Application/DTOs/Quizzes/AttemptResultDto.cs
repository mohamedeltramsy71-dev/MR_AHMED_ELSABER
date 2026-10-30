namespace LmsPlatform.Application.DTOs.Quizzes;

public class AttemptResultDto
{
    public int AttemptId { get; set; }
    public int QuizId { get; set; }
    public string QuizTitle { get; set; } = null!;
    public int AttemptNumber { get; set; }
    public decimal? Score { get; set; }
    public decimal TotalPoints { get; set; }
    public decimal? Percent { get; set; }
    public bool? IsPassed { get; set; }
    public byte PassingPercent { get; set; }
    public DateTime? SubmittedAt { get; set; }
    public bool CourseCompleted { get; set; }
    public bool CertificateAvailable { get; set; }

    /// null لو المدرس مغلق إظهار الإجابات الصحيحة
    public List<ReviewQuestionDto>? Review { get; set; }
}

public class ReviewQuestionDto
{
    public int QuestionId { get; set; }
    public string Text { get; set; } = null!;
    public decimal Points { get; set; }
    public decimal EarnedPoints { get; set; }
    public bool IsCorrect { get; set; }
    public string? Explanation { get; set; }
    public List<ReviewOptionDto> Options { get; set; } = new();
}

public class ReviewOptionDto
{
    public int Id { get; set; }
    public string Text { get; set; } = null!;
    public bool IsCorrect { get; set; }
    public bool WasSelected { get; set; }
}