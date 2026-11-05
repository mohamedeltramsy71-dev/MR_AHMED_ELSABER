using LmsPlatform.Application.Common;
using Xunit;

namespace LmsPlatform.Tests.Unit;

public class DashboardRulesTests
{
    private static readonly DateTime Today = new(2026, 11, 4, 15, 30, 0, DateTimeKind.Utc);

    [Fact]
    public void Returns30ConsecutiveDays_EndingToday()
    {
        var series = DashboardRules.FillDailySeries(Today, 30, new Dictionary<DateTime, int>());

        Assert.Equal(30, series.Count);
        Assert.Equal("2026-10-06", series.First().Date);
        Assert.Equal("2026-11-04", series.Last().Date);
    }

    [Fact]
    public void DaysAreStrictlyAscending_AndUnique()
    {
        var series = DashboardRules.FillDailySeries(Today, 30, new Dictionary<DateTime, int>());

        Assert.Equal(series.Select(s => s.Date).OrderBy(d => d), series.Select(s => s.Date));
        Assert.Equal(30, series.Select(s => s.Date).Distinct().Count());
    }

    [Fact]
    public void EmptyDays_AreZero()
        => Assert.All(DashboardRules.FillDailySeries(Today, 30, new Dictionary<DateTime, int>()),
            d => Assert.Equal(0, d.Count));

    [Fact]
    public void KnownDays_GetTheirCounts()
    {
        var counts = new Dictionary<DateTime, int>
        {
            [new DateTime(2026, 11, 4)] = 3,
            [new DateTime(2026, 10, 6)] = 5,
            [new DateTime(2026, 10, 20)] = 1
        };

        var series = DashboardRules.FillDailySeries(Today, 30, counts);

        Assert.Equal(3, series.Single(s => s.Date == "2026-11-04").Count);
        Assert.Equal(5, series.Single(s => s.Date == "2026-10-06").Count);
        Assert.Equal(1, series.Single(s => s.Date == "2026-10-20").Count);
        Assert.Equal(9, series.Sum(s => s.Count));
    }

    [Fact]
    public void KeysOutsideTheRange_AreIgnored()
    {
        var counts = new Dictionary<DateTime, int>
        {
            [new DateTime(2026, 10, 5)] = 7,    // قبل أول يوم
            [new DateTime(2026, 11, 5)] = 9     // بعد آخر يوم
        };

        Assert.Equal(0, DashboardRules.FillDailySeries(Today, 30, counts).Sum(s => s.Count));
    }

    [Fact]
    public void TimeOfDay_InLastDay_IsIgnored()
        => Assert.Equal("2026-11-04", DashboardRules.FillDailySeries(Today, 1, new Dictionary<DateTime, int>())[0].Date);

    [Theory]
    [InlineData(0, 1)]     // حد أدنى يوم واحد
    [InlineData(-5, 1)]
    [InlineData(7, 7)]
    public void DaysCount_IsClamped(int days, int expected)
        => Assert.Equal(expected, DashboardRules.FillDailySeries(Today, days, new Dictionary<DateTime, int>()).Count);

    [Fact]
    public void CrossesMonthAndYearBoundaries()
    {
        var series = DashboardRules.FillDailySeries(new DateTime(2027, 1, 2), 5, new Dictionary<DateTime, int>());

        Assert.Equal(new[] { "2026-12-29", "2026-12-30", "2026-12-31", "2027-01-01", "2027-01-02" },
            series.Select(s => s.Date));
    }
}