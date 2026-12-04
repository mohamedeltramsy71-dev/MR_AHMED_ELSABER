using LmsPlatform.Application.Common;
using Xunit;

namespace LmsPlatform.Tests.Unit;

public class VideoUrlTests
{
    [Theory]
    [InlineData("https://www.youtube.com/watch?v=dQw4w9WgXcQ")]
    [InlineData("https://youtube.com/watch?v=dQw4w9WgXcQ&t=30s")]
    [InlineData("https://m.youtube.com/watch?feature=share&v=dQw4w9WgXcQ")]
    [InlineData("https://youtu.be/dQw4w9WgXcQ?si=abc")]
    [InlineData("https://www.youtube.com/embed/dQw4w9WgXcQ")]
    [InlineData("https://www.youtube.com/shorts/dQw4w9WgXcQ")]
    [InlineData("https://www.youtube-nocookie.com/embed/dQw4w9WgXcQ")]
    [InlineData("https://WWW.YOUTUBE.COM/watch?v=dQw4w9WgXcQ")]
    public void YouTube_Parses(string url)
    {
        var p = VideoUrl.TryParse(url);

        Assert.NotNull(p);
        Assert.Equal(VideoProvider.YouTube, p!.Provider);
        Assert.Equal("youtube", p.ProviderName);
        Assert.Equal("dQw4w9WgXcQ", p.VideoId);
        Assert.Equal("https://www.youtube-nocookie.com/embed/dQw4w9WgXcQ", p.EmbedUrl);
    }

    [Theory]
    [InlineData("https://vimeo.com/123456789", "https://player.vimeo.com/video/123456789")]
    [InlineData("https://vimeo.com/123456789/abcdef1234", "https://player.vimeo.com/video/123456789?h=abcdef1234")]
    [InlineData("https://player.vimeo.com/video/123456789?h=abcdef1234", "https://player.vimeo.com/video/123456789?h=abcdef1234")]
    public void Vimeo_Parses(string url, string embed)
    {
        var p = VideoUrl.TryParse(url);

        Assert.NotNull(p);
        Assert.Equal(VideoProvider.Vimeo, p!.Provider);
        Assert.Equal("123456789", p.VideoId);
        Assert.Equal(embed, p.EmbedUrl);
    }

    [Theory]
    [InlineData("https://drive.google.com/file/d/1AbCdEfGhIjKlMnOp/view?usp=sharing")]
    [InlineData("https://drive.google.com/file/d/1AbCdEfGhIjKlMnOp/preview")]
    [InlineData("https://drive.google.com/open?id=1AbCdEfGhIjKlMnOp")]
    public void Drive_Parses(string url)
    {
        var p = VideoUrl.TryParse(url);

        Assert.NotNull(p);
        Assert.Equal(VideoProvider.GoogleDrive, p!.Provider);
        Assert.Equal("drive", p.ProviderName);
        Assert.Equal("1AbCdEfGhIjKlMnOp", p.VideoId);
        Assert.Equal("https://drive.google.com/file/d/1AbCdEfGhIjKlMnOp/preview", p.EmbedUrl);
    }

    [Theory]
    [InlineData("http://www.youtube.com/watch?v=dQw4w9WgXcQ")]               // ليس https
    [InlineData("https://www.youtube.com/watch?v=short")]                     // ID غير صالح
    [InlineData("https://www.youtube.com/watch")]                             // بدون v
    [InlineData("https://www.youtube.com/channel/UCabcdefghijklmnop")]        // مش فيديو
    [InlineData("https://youtube.com.evil.com/watch?v=dQw4w9WgXcQ")]          // خدعة النطاق
    [InlineData("https://youtu.be@evil.com/dQw4w9WgXcQ")]                     // خدعة userinfo
    [InlineData("https://www.youtube.com@evil.com/watch?v=dQw4w9WgXcQ")]      // خدعة userinfo
    [InlineData("https://evil.com/youtube.com/watch?v=dQw4w9WgXcQ")]          // المضيف في المسار
    [InlineData("https://vimeo.com/abc")]                                     // ID غير رقمي
    [InlineData("https://drive.google.com/drive/folders/1AbCdEfGhIjKlMnOp")]  // فولدر مش ملف
    [InlineData("https://iframe.mediadelivery.net/embed/1/a")]                // Bunny (لم يعد مدعومًا)
    [InlineData("javascript:alert(1)")]
    [InlineData("")]
    [InlineData(null)]
    public void Rejects_Invalid(string? url)
        => Assert.Null(VideoUrl.TryParse(url));
}