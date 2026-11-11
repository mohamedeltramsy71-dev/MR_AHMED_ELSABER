using LmsPlatform.Application.DTOs.Email;
using LmsPlatform.Application.Options;
using LmsPlatform.Infrastructure.Services;
using Xunit;

namespace LmsPlatform.Tests.Integration;

public class EmailTemplateRendererTests
{
    private static EmailTemplateRenderer Create(string baseUrl = "https://lms.example.com", string lang = "ar")
    {
        var dir = Directory.CreateTempSubdirectory().FullName;

        File.WriteAllText(Path.Combine(dir, "_layout.html"),
            "<html dir=\"{{dir}}\"><body>{{platform}}|{{content}}</body></html>");
        File.WriteAllText(Path.Combine(dir, "_default.html"), "<h2>{{title}}</h2><p>{{body}}</p>{{button}}");
        File.WriteAllText(Path.Combine(dir, "Special.html"), "SPECIAL {{title}}");

        var app = new AppOptions { PublicBaseUrl = baseUrl, PlatformName = "منصة", DefaultLanguage = lang };
        return new EmailTemplateRenderer(Microsoft.Extensions.Options.Options.Create(app), dir);
    }

    [Fact]
    public void Subject_IsTheTitle()
        => Assert.Equal("تسجيل جديد", Create().Render(null, new EmailModel("تسجيل جديد", "نص", null)).Subject);

    [Fact]
    public void UserContent_IsHtmlEncoded()
    {
        var r = Create().Render(null, new EmailModel("<script>x</script>", "<b>جسم</b>", null));

        Assert.DoesNotContain("<script>", r.Html);
        Assert.DoesNotContain("<b>", r.Html);
        Assert.Contains("&lt;script&gt;", r.Html);
    }

    [Fact]
    public void RelativePath_BecomesAbsoluteLink()
    {
        var r = Create().Render("ChatToStudent", new EmailModel("t", "b", "/student/chat"));

        Assert.Contains("href=\"https://lms.example.com/student/chat\"", r.Html);
        Assert.Contains("فتح المحادثة", r.Html);
    }

    [Fact]
    public void FullHttpsUrl_IsKept()
        => Assert.Contains("href=\"https://other.com/x\"",
            Create().Render(null, new EmailModel("t", "b", "https://other.com/x")).Html);

    [Fact]
    public void JavascriptScheme_IsNeverUsedAsLink()
    {
        var r = Create().Render(null, new EmailModel("t", "b", "javascript:alert(1)"));

        Assert.DoesNotContain("href=\"javascript:", r.Html);
    }

    [Fact]
    public void QuotesInUrl_AreEncoded()
    {
        var r = Create().Render(null, new EmailModel("t", "b", "/x?a=\"b\""));

        Assert.DoesNotContain("a=\"b\"", r.Html);
        Assert.Contains("&quot;", r.Html);
    }

    [Fact]
    public void NoActionPath_NoButton()
        => Assert.DoesNotContain("<a ", Create().Render(null, new EmailModel("t", "b", null)).Html);

    [Fact]
    public void NoBaseUrl_NoButton()
        => Assert.DoesNotContain("<a ", Create(baseUrl: "").Render(null, new EmailModel("t", "b", "/x")).Html);

    [Fact]
    public void UserText_IsNotTreatedAsTemplate()
    {
        var r = Create().Render(null, new EmailModel("{{platform}}", "{{content}}", null));

        Assert.Contains("{{platform}}", r.Html);
        Assert.Contains("{{content}}", r.Html);
    }

    [Fact]
    public void Newlines_BecomeBr()
        => Assert.Contains("سطر1<br>سطر2", Create().Render(null, new EmailModel("t", "سطر1\nسطر2", null)).Html);

    [Fact]
    public void SpecificTemplate_OverridesDefault()
        => Assert.Contains("SPECIAL", Create().Render("Special", new EmailModel("t", "b", null)).Html);

    [Theory]
    [InlineData("Unknown")]
    [InlineData("../../Special")]
    [InlineData("..\\Special")]
    [InlineData("")]
    public void UnknownOrUnsafeTemplate_FallsBackToDefault(string template)
        => Assert.DoesNotContain("SPECIAL", Create().Render(template, new EmailModel("t", "b", null)).Html);

    [Fact]
    public void Arabic_IsRtl_English_IsLtr()
    {
        Assert.Contains("dir=\"rtl\"", Create(lang: "ar").Render(null, new EmailModel("t", "b", null)).Html);
        Assert.Contains("dir=\"ltr\"", Create(lang: "en").Render(null, new EmailModel("t", "b", null)).Html);
    }
}