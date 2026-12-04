using LmsPlatform.Application.DTOs.Courses;
using LmsPlatform.Application.Options;
using LmsPlatform.Application.Validators;
using LmsPlatform.Domain.Enums;
using Xunit;

namespace LmsPlatform.Tests.Unit;

public class LessonVideoUrlTests
{
    private static UpsertLessonRequestValidator Create(params string[] providers)
        => new(Microsoft.Extensions.Options.Options.Create(new VideoOptions { AllowedProviders = providers }));

    private static UpsertLessonRequest Video(string url) => new()
    {
        Title = "درس",
        LessonType = LessonType.Video,
        ContentUrl = url
    };

    [Theory]
    [InlineData("https://www.youtube.com/watch?v=dQw4w9WgXcQ")]
    [InlineData("https://youtu.be/dQw4w9WgXcQ")]
    [InlineData("https://vimeo.com/123456789")]
    [InlineData("https://drive.google.com/file/d/1AbCdEfGhIjKlMnOp/view?usp=sharing")]
    public void Allows_AllProviders_ByDefault(string url)
        => Assert.True(Create().Validate(Video(url)).IsValid);

    [Theory]
    [InlineData("https://iframe.mediadelivery.net/embed/1/a")]
    [InlineData("https://example.com/video.mp4")]
    [InlineData("javascript:alert(1)")]
    [InlineData("")]
    public void Rejects_UnsupportedUrls(string url)
        => Assert.False(Create().Validate(Video(url)).IsValid);

    [Fact]
    public void Respects_ConfiguredProviders()
    {
        var validator = Create("YouTube");

        Assert.True(validator.Validate(Video("https://youtu.be/dQw4w9WgXcQ")).IsValid);
        Assert.False(validator.Validate(Video("https://vimeo.com/123456789")).IsValid);
    }

    [Fact]
    public void PdfAndText_DoNotRequireVideoUrl()
    {
        var v = Create();

        Assert.True(v.Validate(new UpsertLessonRequest { Title = "ملخص", LessonType = LessonType.Pdf }).IsValid);
        Assert.True(v.Validate(new UpsertLessonRequest { Title = "شرح", LessonType = LessonType.Text, TextContent = "<p>x</p>" }).IsValid);
    }
}