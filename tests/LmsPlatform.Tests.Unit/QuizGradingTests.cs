using LmsPlatform.Application.Common;
using Xunit;

namespace LmsPlatform.Tests.Unit;

public class QuizGradingTests
{
    private static QuestionKey Q(int id, decimal points, params int[] correct)
        => new(id, points, correct.ToHashSet());

    private static IReadOnlyDictionary<int, IReadOnlySet<int>> A(params (int Question, int[] Options)[] answers)
        => answers.ToDictionary(a => a.Question, a => (IReadOnlySet<int>)a.Options.ToHashSet());

    // ---- اختيار واحد / صح وخطأ ----
    [Fact]
    public void Single_Correct_GetsFullPoints()
    {
        var r = QuizGrader.Grade(new[] { Q(1, 2, 10) }, A((1, new[] { 10 })), 60);
        Assert.Equal(2m, r.Score);
        Assert.Equal(100m, r.Percent);
        Assert.True(r.IsPassed);
    }

    [Fact]
    public void Single_Wrong_GetsZero()
    {
        var r = QuizGrader.Grade(new[] { Q(1, 2, 10) }, A((1, new[] { 11 })), 60);
        Assert.Equal(0m, r.Score);
        Assert.False(r.IsPassed);
    }

    [Fact]
    public void Single_TwoOptionsSelected_IsWrong()
    {
        var r = QuizGrader.Grade(new[] { Q(1, 1, 10) }, A((1, new[] { 10, 11 })), 60);
        Assert.Equal(0m, r.Score);
    }

    // ---- متعدد الإجابات ----
    [Fact]
    public void Multiple_ExactMatch_GetsFullPoints()
    {
        var r = QuizGrader.Grade(new[] { Q(1, 3, 4, 6) }, A((1, new[] { 6, 4 })), 60);
        Assert.Equal(3m, r.Score);
    }

    [Fact]
    public void Multiple_MissingOneCorrect_GetsZero()
    {
        var r = QuizGrader.Grade(new[] { Q(1, 3, 4, 6) }, A((1, new[] { 4 })), 60);
        Assert.Equal(0m, r.Score);
    }

    [Fact]
    public void Multiple_ExtraWrongOption_GetsZero()
    {
        var r = QuizGrader.Grade(new[] { Q(1, 3, 4, 6) }, A((1, new[] { 4, 6, 5 })), 60);
        Assert.Equal(0m, r.Score);
    }

    [Fact]
    public void Multiple_SelectingEverything_GetsZero()
    {
        var r = QuizGrader.Grade(new[] { Q(1, 3, 4, 6) }, A((1, new[] { 4, 5, 6, 7 })), 60);
        Assert.Equal(0m, r.Score);
    }

    // ---- بدون إجابة ----
    [Fact]
    public void Unanswered_GetsZero_ButCountsInTotal()
    {
        var r = QuizGrader.Grade(new[] { Q(1, 2, 10), Q(2, 3, 20) }, A((1, new[] { 10 })), 60);
        Assert.Equal(2m, r.Score);
        Assert.Equal(5m, r.TotalPoints);
        Assert.Equal(40m, r.Percent);
    }

    [Fact]
    public void EmptySelection_GetsZero()
    {
        var r = QuizGrader.Grade(new[] { Q(1, 1, 10) }, A((1, Array.Empty<int>())), 60);
        Assert.Equal(0m, r.Score);
    }

    [Fact]
    public void NoAnswersAtAll_GetsZeroAndFails()
    {
        var r = QuizGrader.Grade(new[] { Q(1, 1, 10) }, A(), 60);
        Assert.Equal(0m, r.Percent);
        Assert.False(r.IsPassed);
    }

    // ---- النسبة والنجاح ----
    [Fact]
    public void MixedScoring_ComputesPercent()
    {
        var qs = new[] { Q(1, 2, 10), Q(2, 3, 20), Q(3, 1, 30) };
        var r = QuizGrader.Grade(qs, A((1, new[] { 10 }), (2, new[] { 99 }), (3, new[] { 30 })), 60);

        Assert.Equal(3m, r.Score);
        Assert.Equal(6m, r.TotalPoints);
        Assert.Equal(50m, r.Percent);
        Assert.False(r.IsPassed);
    }

    [Fact]
    public void ExactlyAtPassingPercent_Passes()
    {
        var qs = new[] { Q(1, 3, 10), Q(2, 2, 20) };
        var r = QuizGrader.Grade(qs, A((1, new[] { 10 })), 60);   // 3 من 5 = 60%

        Assert.Equal(60m, r.Percent);
        Assert.True(r.IsPassed);
    }

    [Fact]
    public void JustBelowPassingPercent_Fails()
    {
        var qs = new[] { Q(1, 59, 10), Q(2, 41, 20) };
        var r = QuizGrader.Grade(qs, A((1, new[] { 10 })), 60);   // 59%

        Assert.False(r.IsPassed);
    }

    [Fact]
    public void PassingDecision_IsNotAffectedByRounding()
    {
        // 59.996% تُقرَّب إلى 60.00 لكنها لا تُنجِّح
        var qs = new[] { Q(1, 59996, 10), Q(2, 40004, 20) };
        var r = QuizGrader.Grade(qs, A((1, new[] { 10 })), 60);

        Assert.Equal(60m, r.Percent);
        Assert.False(r.IsPassed);
    }

    [Fact]
    public void Percent_IsRoundedToTwoDecimals()
    {
        var qs = new[] { Q(1, 1, 10), Q(2, 1, 20), Q(3, 1, 30) };
        var r = QuizGrader.Grade(qs, A((1, new[] { 10 })), 60);

        Assert.Equal(33.33m, r.Percent);
    }

    [Fact]
    public void ZeroTotalPoints_NeverPasses()
    {
        var r = QuizGrader.Grade(Array.Empty<QuestionKey>(), A(), 1);

        Assert.Equal(0m, r.Percent);
        Assert.False(r.IsPassed);
    }

    [Fact]
    public void QuestionWithoutCorrectOption_IsNeverCorrect()
    {
        var r = QuizGrader.Grade(new[] { Q(1, 1) }, A((1, Array.Empty<int>())), 1);
        Assert.Equal(0m, r.Score);
    }

    // ---- تفاصيل ----
    [Fact]
    public void Details_ReportEachQuestion()
    {
        var qs = new[] { Q(1, 1, 10), Q(2, 1, 20) };
        var r = QuizGrader.Grade(qs, A((1, new[] { 10 }), (2, new[] { 21 })), 60);

        Assert.Equal(new[] { true, false }, r.Questions.Select(x => x.IsCorrect));
    }
}