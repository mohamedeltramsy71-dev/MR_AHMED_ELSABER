using LmsPlatform.Application.DTOs.Courses;
using LmsPlatform.Application.Options;
using LmsPlatform.Application.Validators;
using LmsPlatform.Domain.Enums;
using Xunit;

namespace LmsPlatform.Tests.Unit;

public class LessonVideoUrlTests
{
    private static UpsertLessonRequestValidator Create(params string[] hosts)
        => new(Microsoft.Extensions.Options.Options.Create(new VideoOptions { AllowedHosts = hosts }));

    private static UpsertLessonRequest Video(string url) => new()
    {
        Title = "درس",
        LessonType = LessonType.Video,
        ContentUrl = url
    };

    [Theory]
    [InlineData("https://iframe.mediadelivery.net/embed/12345/abc-def")]
    [InlineData("https://player.mediadelivery.net/embed/12345/abc-def")]
    [InlineData("https://IFRAME.mediadelivery.net/embed/1/a")]
    public void Allows_BunnyHosts_ByDefault(string url)
        => Assert.True(Create().Validate(Video(url)).IsValid);

    [Theory]
    [InlineData("http://iframe.mediadelivery.net/embed/1/a")]               // ليس https
    [InlineData("https://youtu.be/xxxx")]                                   // مزوّد غير معتمد
    [InlineData("https://iframe.mediadelivery.net.evil.com/embed/1/a")]     // خدعة النطاق
    [InlineData("https://iframe.mediadelivery.net@evil.com/embed/1/a")]     // خدعة userinfo
    [InlineData("https://evil.com/iframe.mediadelivery.net")]               // المضيف في المسار
    [InlineData("javascript:alert(1)")]
    [InlineData("")]
    public void Rejects_UnapprovedUrls(string url)
        => Assert.False(Create().Validate(Video(url)).IsValid);

    [Fact]
    public void Allows_CustomConfiguredHosts()
    {
        var validator = Create("youtu.be");

        Assert.True(validator.Validate(Video("https://youtu.be/xxxx")).IsValid);
        Assert.False(validator.Validate(Video("https://iframe.mediadelivery.net/embed/1/a")).IsValid);
    }

    [Fact]
    public void PdfAndText_DoNotRequireVideoUrl()
    {
        var v = Create();

        Assert.True(v.Validate(new UpsertLessonRequest { Title = "ملخص", LessonType = LessonType.Pdf }).IsValid);
        Assert.True(v.Validate(new UpsertLessonRequest { Title = "شرح", LessonType = LessonType.Text, TextContent = "<p>x</p>" }).IsValid);
    }
}