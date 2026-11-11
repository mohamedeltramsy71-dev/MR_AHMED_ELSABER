using LmsPlatform.Application.Common;
using Xunit;

namespace LmsPlatform.Tests.Unit;

public class EmailRetryPolicyTests
{
    [Theory]
    [InlineData(1, 1)]
    [InlineData(2, 5)]
    [InlineData(3, 15)]
    [InlineData(4, 60)]
    [InlineData(5, 60)]    // لا يتجاوز آخر تأخير
    [InlineData(99, 60)]
    [InlineData(0, 1)]     // قيمة غير منطقية تُعامَل كأول محاولة
    public void Delay_GrowsThenCaps(int attempts, int expectedMinutes)
        => Assert.Equal(TimeSpan.FromMinutes(expectedMinutes), EmailRetryPolicy.Delay(attempts));

    [Theory]
    [InlineData(1, 5, false)]
    [InlineData(4, 5, false)]
    [InlineData(5, 5, true)]
    [InlineData(6, 5, true)]
    [InlineData(1, 1, true)]
    [InlineData(1, 0, true)]   // الحد الأدنى محاولة واحدة
    public void IsExhausted_AfterMaxAttempts(int attempts, int max, bool expected)
        => Assert.Equal(expected, EmailRetryPolicy.IsExhausted(attempts, max));
}