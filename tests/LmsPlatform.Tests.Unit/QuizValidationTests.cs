using LmsPlatform.Application.DTOs.Quizzes;
using LmsPlatform.Application.Validators;
using LmsPlatform.Domain.Enums;
using Xunit;

namespace LmsPlatform.Tests.Unit;

public class QuizValidationTests
{
    private static readonly UpsertQuestionRequestValidator Question = new();
    private static readonly UpsertQuizRequestValidator Quiz = new();

    private static UpsertQuestionRequest Q(QuestionType type, params bool[] correct) => new()
    {
        Text = "سؤال",
        QuestionType = type,
        Points = 1,
        Options = correct.Select((c, i) => new UpsertOptionRequest { Text = $"اختيار {i + 1}", IsCorrect = c }).ToList()
    };

    // ---- SingleChoice ----
    [Fact]
    public void Single_TwoOptions_OneCorrect_Valid()
        => Assert.True(Question.Validate(Q(QuestionType.SingleChoice, true, false)).IsValid);

    [Fact]
    public void Single_OneOption_Invalid()
        => Assert.False(Question.Validate(Q(QuestionType.SingleChoice, true)).IsValid);

    [Fact]
    public void Single_TwoCorrect_Invalid()
        => Assert.False(Question.Validate(Q(QuestionType.SingleChoice, true, true, false)).IsValid);

    [Fact]
    public void Single_NoCorrect_Invalid()
        => Assert.False(Question.Validate(Q(QuestionType.SingleChoice, false, false)).IsValid);

    // ---- MultipleChoice ----
    [Fact]
    public void Multiple_ThreeOptions_TwoCorrect_Valid()
        => Assert.True(Question.Validate(Q(QuestionType.MultipleChoice, true, true, false)).IsValid);

    [Fact]
    public void Multiple_AllCorrect_Valid()
        => Assert.True(Question.Validate(Q(QuestionType.MultipleChoice, true, true, true)).IsValid);

    [Fact]
    public void Multiple_TwoOptions_Invalid()
        => Assert.False(Question.Validate(Q(QuestionType.MultipleChoice, true, false)).IsValid);

    [Fact]
    public void Multiple_NoCorrect_Invalid()
        => Assert.False(Question.Validate(Q(QuestionType.MultipleChoice, false, false, false)).IsValid);

    // ---- TrueFalse ----
    [Fact]
    public void TrueFalse_TwoOptions_OneCorrect_Valid()
        => Assert.True(Question.Validate(Q(QuestionType.TrueFalse, false, true)).IsValid);

    [Fact]
    public void TrueFalse_ThreeOptions_Invalid()
        => Assert.False(Question.Validate(Q(QuestionType.TrueFalse, true, false, false)).IsValid);

    [Fact]
    public void TrueFalse_BothCorrect_Invalid()
        => Assert.False(Question.Validate(Q(QuestionType.TrueFalse, true, true)).IsValid);

    // ---- عام ----
    [Fact]
    public void TooManyOptions_Invalid()
        => Assert.False(Question.Validate(Q(QuestionType.MultipleChoice,
            Enumerable.Repeat(true, 11).ToArray())).IsValid);

    [Fact]
    public void EmptyText_Invalid()
    {
        var q = Q(QuestionType.SingleChoice, true, false);
        q.Text = "";
        Assert.False(Question.Validate(q).IsValid);
    }

    [Fact]
    public void EmptyOptionText_Invalid()
    {
        var q = Q(QuestionType.SingleChoice, true, false);
        q.Options[1].Text = "";
        Assert.False(Question.Validate(q).IsValid);
    }

    [Theory]
    [InlineData(0)]
    [InlineData(-1)]
    [InlineData(101)]
    public void Points_OutOfRange_Invalid(int points)
    {
        var q = Q(QuestionType.SingleChoice, true, false);
        q.Points = points;
        Assert.False(Question.Validate(q).IsValid);
    }

    [Theory]
    [InlineData("https://cdn.example.com/a.png", true)]
    [InlineData("/uploads/quiz/a.png", true)]
    [InlineData("http://example.com/a.png", false)]
    [InlineData("javascript:alert(1)", false)]
    public void ImageUrl_OnlyHttpsOrUploads(string url, bool valid)
    {
        var q = Q(QuestionType.SingleChoice, true, false);
        q.ImageUrl = url;
        Assert.Equal(valid, Question.Validate(q).IsValid);
    }

    // ---- الكويز ----
    [Fact]
    public void Quiz_Defaults_Valid()
        => Assert.True(Quiz.Validate(new UpsertQuizRequest { Title = "اختبار" }).IsValid);

    [Theory]
    [InlineData(0)]
    [InlineData(101)]
    public void Quiz_PassingPercent_OutOfRange_Invalid(int percent)
        => Assert.False(Quiz.Validate(new UpsertQuizRequest { Title = "اختبار", PassingPercent = percent }).IsValid);

    [Fact]
    public void Quiz_ZeroTimeLimit_Invalid()
        => Assert.False(Quiz.Validate(new UpsertQuizRequest { Title = "اختبار", TimeLimitMinutes = 0 }).IsValid);

    [Fact]
    public void Quiz_ZeroMaxAttempts_Invalid()
        => Assert.False(Quiz.Validate(new UpsertQuizRequest { Title = "اختبار", MaxAttempts = 0 }).IsValid);

    [Fact]
    public void Quiz_EmptyTitle_Invalid()
        => Assert.False(Quiz.Validate(new UpsertQuizRequest { Title = "" }).IsValid);
}