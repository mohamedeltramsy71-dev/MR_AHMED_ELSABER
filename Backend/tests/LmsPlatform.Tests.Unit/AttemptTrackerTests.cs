using LmsPlatform.Application.Common;
using LmsPlatform.Application.Common.Exceptions;
using Microsoft.Extensions.Caching.Memory;
using Xunit;

namespace LmsPlatform.Tests.Unit;

public class AttemptTrackerTests
{
    private static readonly DateTime T0 = new(2026, 10, 28, 0, 0, 0, DateTimeKind.Utc);

    private static AttemptTracker Create()
        => new(new MemoryCache(new MemoryCacheOptions()), 5, TimeSpan.FromMinutes(10));

    [Fact]
    public void NotLocked_Initially()
        => Create().EnsureNotLocked("k", T0);

    [Fact]
    public void Failures_CountDown_ThenLock()
    {
        var t = Create();
        var left = new List<int>();

        for (var i = 0; i < 5; i++) left.Add(t.RegisterFailure("k", T0));

        Assert.Equal(new[] { 4, 3, 2, 1, 0 }, left);

        var ex = Assert.Throws<AppException>(() => t.EnsureNotLocked("k", T0));
        Assert.Equal("ACCESS_CODE_LOCKED", ex.Code);
        Assert.Equal(429, ex.StatusCode);
        Assert.Equal(600, (int)ex.Extensions!["retryAfterSeconds"]!);
    }

    [Fact]
    public void FourFailures_DoNotLock()
    {
        var t = Create();
        for (var i = 0; i < 4; i++) t.RegisterFailure("k", T0);

        t.EnsureNotLocked("k", T0);
    }

    [Fact]
    public void Unlocks_AfterLockDuration()
    {
        var t = Create();
        for (var i = 0; i < 5; i++) t.RegisterFailure("k", T0);

        t.EnsureNotLocked("k", T0.AddMinutes(10).AddSeconds(1));
    }

    [Fact]
    public void RetryAfter_ShrinksOverTime()
    {
        var t = Create();
        for (var i = 0; i < 5; i++) t.RegisterFailure("k", T0);

        var ex = Assert.Throws<AppException>(() => t.EnsureNotLocked("k", T0.AddMinutes(4)));
        Assert.Equal(360, (int)ex.Extensions!["retryAfterSeconds"]!);
    }

    [Fact]
    public void Keys_AreIndependent()
    {
        var t = Create();
        for (var i = 0; i < 5; i++) t.RegisterFailure("student-1", T0);

        t.EnsureNotLocked("student-2", T0);
    }

    [Fact]
    public void Reset_ClearsFailures()
    {
        var t = Create();
        for (var i = 0; i < 5; i++) t.RegisterFailure("k", T0);

        t.Reset("k");

        t.EnsureNotLocked("k", T0);
        Assert.Equal(4, t.RegisterFailure("k", T0));
    }

    [Fact]
    public void Window_Restarts_AfterLockDurationPasses()
    {
        var t = Create();
        for (var i = 0; i < 4; i++) t.RegisterFailure("k", T0);

        // بعد أكثر من 10 دقائق من أول محاولة تبدأ نافذة جديدة
        Assert.Equal(4, t.RegisterFailure("k", T0.AddMinutes(11)));
    }
}