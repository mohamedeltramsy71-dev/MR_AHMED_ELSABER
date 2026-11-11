using LmsPlatform.API.Hubs;
using LmsPlatform.Application.Options;
using Xunit;

namespace LmsPlatform.Tests.Integration;

public class HubRateLimiterTests
{
    private static HubRateLimiter Create(int messages = 3, int typing = 2)
        => new(Microsoft.Extensions.Options.Options.Create(new RateLimitOptions
        {
            ChatMessagesPerMinute = messages,
            TypingPerMinute = typing
        }));

    [Fact]
    public void Messages_AreLimitedPerUser()
    {
        using var limiter = Create(messages: 3);

        Assert.True(limiter.TryAcquire("SendMessage", 1));
        Assert.True(limiter.TryAcquire("SendMessage", 1));
        Assert.True(limiter.TryAcquire("SendMessage", 1));
        Assert.False(limiter.TryAcquire("SendMessage", 1));
        Assert.False(limiter.TryAcquire("SendMessage", 1));
    }

    [Fact]
    public void Users_AreIndependent()
    {
        using var limiter = Create(messages: 1);

        Assert.True(limiter.TryAcquire("SendMessage", 1));
        Assert.False(limiter.TryAcquire("SendMessage", 1));

        Assert.True(limiter.TryAcquire("SendMessage", 2));
    }

    [Fact]
    public void TypingAndRead_UseTheirOwnLimit()
    {
        using var limiter = Create(messages: 10, typing: 2);

        Assert.True(limiter.TryAcquire("Typing", 1));
        Assert.True(limiter.TryAcquire("Typing", 1));
        Assert.False(limiter.TryAcquire("Typing", 1));
    }

    [Fact]
    public void Methods_DoNotShareACounter()
    {
        using var limiter = Create(messages: 1, typing: 1);

        Assert.True(limiter.TryAcquire("SendMessage", 1));
        Assert.False(limiter.TryAcquire("SendMessage", 1));

        Assert.True(limiter.TryAcquire("Typing", 1));
        Assert.True(limiter.TryAcquire("MarkAsRead", 1));
    }

    [Fact]
    public void ZeroConfiguredLimit_StillAllowsOne()
    {
        using var limiter = Create(messages: 0);

        Assert.True(limiter.TryAcquire("SendMessage", 1));
        Assert.False(limiter.TryAcquire("SendMessage", 1));
    }
}