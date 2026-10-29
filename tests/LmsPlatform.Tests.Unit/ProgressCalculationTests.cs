using LmsPlatform.Application.Common;
using Xunit;

namespace LmsPlatform.Tests.Unit;

public class ProgressCalculationTests
{
    [Theory]
    [InlineData(5, 10, 50)]
    [InlineData(0, 10, 0)]
    [InlineData(10, 10, 100)]
    [InlineData(1, 3, 33.33)]
    [InlineData(2, 3, 66.67)]
    [InlineData(0, 0, 0)]      // لا دروس
    [InlineData(5, 3, 100)]    // لا يتجاوز 100
    [InlineData(-1, 3, 0)]     // لا ينزل عن صفر
    public void Percent_IsCompletedOverTotal(int completed, int total, double expected)
        => Assert.Equal((decimal)expected, ProgressRules.Percent(completed, total));
}