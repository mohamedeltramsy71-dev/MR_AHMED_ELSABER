using LmsPlatform.Application.Common;

namespace LmsPlatform.Application.DTOs.Quizzes;

public class QuizAttemptListItemDto
{
    public int AttemptId { get; set; }
    public int StudentId { get; set; }
    public string StudentName { get; set; } = null!;
    public int AttemptNumber { get; set; }
    public decimal? Score { get; set; }
    public decimal TotalPoints { get; set; }
    public decimal? Percent { get; set; }
    public bool? IsPassed { get; set; }
    public DateTime? SubmittedAt { get; set; }
}

public class QuizAttemptsSummaryDto
{
    public int AttemptsCount { get; set; }
    public int StudentsCount { get; set; }
    public int PassedStudentsCount { get; set; }

    /// متوسط نسب كل المحاولات المسلَّمة
    public decimal? AveragePercent { get; set; }

    /// الطلاب الذين نجحوا في إحدى محاولاتهم ÷ الطلاب الذين حاولوا
    public decimal PassRatePercent { get; set; }
}

public class QuizAttemptsReportDto
{
    public QuizAttemptsSummaryDto Summary { get; set; } = new();
    public PagedResult<QuizAttemptListItemDto> Attempts { get; set; } = new();
}