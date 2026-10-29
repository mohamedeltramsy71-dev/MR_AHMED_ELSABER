using LmsPlatform.Application.Common;
using Xunit;

namespace LmsPlatform.Tests.Unit;

public class CertificateEligibilityTests
{
    private static readonly int[] None = Array.Empty<int>();

    [Fact]
    public void AllLessons_NoRequiredQuizzes_IsCompleted()
        => Assert.True(ProgressRules.IsCourseCompleted(10, 10, None, None));

    [Fact]
    public void MissingLesson_IsNotCompleted()
        => Assert.False(ProgressRules.IsCourseCompleted(10, 9, None, None));

    [Fact]
    public void AllLessons_RequiredQuizNotPassed_IsNotCompleted()
        => Assert.False(ProgressRules.IsCourseCompleted(10, 10, new[] { 1, 2 }, new[] { 1 }));

    [Fact]
    public void AllLessons_AllRequiredQuizzesPassed_IsCompleted()
        => Assert.True(ProgressRules.IsCourseCompleted(10, 10, new[] { 1, 2 }, new[] { 2, 1 }));

    [Fact]
    public void QuizzesPassed_ButLessonsMissing_IsNotCompleted()
        => Assert.False(ProgressRules.IsCourseCompleted(10, 4, new[] { 1 }, new[] { 1 }));

    [Fact]
    public void ExtraPassedQuizzes_AreIgnored()
        => Assert.True(ProgressRules.IsCourseCompleted(3, 3, new[] { 1 }, new[] { 1, 7, 8 }));

    [Fact]
    public void CourseWithoutLessons_IsNeverCompleted()
        => Assert.False(ProgressRules.IsCourseCompleted(0, 0, None, None));
}