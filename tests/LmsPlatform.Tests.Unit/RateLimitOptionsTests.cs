using LmsPlatform.Application.Options;
using Xunit;

namespace LmsPlatform.Tests.Unit;

public class RateLimitOptionsTests
{
    [Fact]
    public void Defaults_MatchTheSpec()
    {
        var o = new RateLimitOptions();

        Assert.Equal(10, o.LoginPerMinute);       // الوثيقة: 10 دخول في الدقيقة
        Assert.Equal(5, o.JoinCodePerMinute);     // الوثيقة: 5 انضمام بالكود في الدقيقة
        Assert.Equal(30, o.ChatMessagesPerMinute);
        Assert.Equal(120, o.TypingPerMinute);
        Assert.Equal(300, o.GeneralPerMinute);
        Assert.Equal(120, o.AnonymousPerMinute);
    }

    [Fact]
    public void SectionName_MatchesAppSettings()
        => Assert.Equal("RateLimiting", RateLimitOptions.SectionName);
}