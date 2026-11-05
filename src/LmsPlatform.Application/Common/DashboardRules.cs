using System.Globalization;
using LmsPlatform.Application.DTOs.Dashboard;

namespace LmsPlatform.Application.Common;

public static class DashboardRules
{
    /// سلسلة أيام متصلة تنتهي في lastDay (بالترتيب التصاعدي)، والأيام الفاضية بصفر
    public static List<DailyCountDto> FillDailySeries(DateTime lastDay, int days,
        IReadOnlyDictionary<DateTime, int> counts)
    {
        days = Math.Max(1, days);
        var last = lastDay.Date;
        var result = new List<DailyCountDto>(days);

        for (var i = days - 1; i >= 0; i--)
        {
            var day = last.AddDays(-i);
            counts.TryGetValue(day, out var count);

            result.Add(new DailyCountDto
            {
                Date = day.ToString("yyyy-MM-dd", CultureInfo.InvariantCulture),
                Count = count
            });
        }

        return result;
    }
}