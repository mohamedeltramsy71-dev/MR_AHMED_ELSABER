using LmsPlatform.Application.Common;
using Microsoft.Extensions.Caching.Memory;
using Xunit;

namespace LmsPlatform.Tests.Unit;

public class EmailThrottleTests
{
    private static readonly DateTime T0 = new(2026, 10, 31, 0, 0, 0, DateTimeKind.Utc);

    private static EmailThrottle Create()
        => new(new MemoryCache(new MemoryCacheOptions()), TimeSpan.FromMinutes(10));

    [Fact]
    public void First_IsAllowed()
        => Assert.True(Create().TryAcquire("c1", T0));

    [Fact]
    public void Second_InsideWindow_IsBlocked()
    {
        var t = Create();
        t.TryAcquire("c1", T0);

        Assert.False(t.TryAcquire("c1", T0.AddMinutes(5)));
    }

    [Fact]
    public void JustBeforeWindowEnds_IsStillBlocked()
    {
        var t = Create();
        t.TryAcquire("c1", T0);

        Assert.False(t.TryAcquire("c1", T0.AddMinutes(10).AddSeconds(-1)));
    }

    [Fact]
    public void AtWindowEnd_IsAllowedAgain()
    {
        var t = Create();
        t.TryAcquire("c1", T0);

        Assert.True(t.TryAcquire("c1", T0.AddMinutes(10)));
    }

    [Fact]
    public void BlockedAttempt_DoesNotExtendTheWindow()
    {
        var t = Create();
        t.TryAcquire("c1", T0);
        t.TryAcquire("c1", T0.AddMinutes(9));   // محظور ولا يمدّ النافذة

        Assert.True(t.TryAcquire("c1", T0.AddMinutes(10)));
    }

    [Fact]
    public void Keys_AreIndependent()
    {
        var t = Create();
        t.TryAcquire("conv-1:teacher", T0);

        Assert.True(t.TryAcquire("conv-2:teacher", T0));
        Assert.True(t.TryAcquire("conv-1:student", T0));
    }

    [Fact]
    public void AfterReacquire_WindowRestarts()
    {
        var t = Create();
        t.TryAcquire("c1", T0);
        t.TryAcquire("c1", T0.AddMinutes(10));

        Assert.False(t.TryAcquire("c1", T0.AddMinutes(15)));
        Assert.True(t.TryAcquire("c1", T0.AddMinutes(20)));
    }
}