using LmsPlatform.Domain.Enums;

namespace LmsPlatform.Application.DTOs.Quizzes;

public class UpsertQuestionRequest
{
    public string Text { get; set; } = "";
    public QuestionType QuestionType { get; set; }
    public decimal Points { get; set; } = 1;
    public string? ImageUrl { get; set; }
    public string? Explanation { get; set; }
    public List<UpsertOptionRequest> Options { get; set; } = new();
}

public class UpsertOptionRequest
{
    /// فارغ للاختيار الجديد، ومعبّأ عند تعديل اختيار موجود
    public int? Id { get; set; }
    public string Text { get; set; } = "";
    public bool IsCorrect { get; set; }
}