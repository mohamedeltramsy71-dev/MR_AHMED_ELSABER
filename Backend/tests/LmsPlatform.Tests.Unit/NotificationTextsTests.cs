using LmsPlatform.Application.Common;
using Xunit;

namespace LmsPlatform.Tests.Unit;

public class NotificationTextsTests
{
    [Fact]
    public void StudentEnrolled_MentionsStudentAndCourse()
    {
        var (title, body) = NotificationTexts.StudentEnrolled("سارة محمد", "أساسيات الفيزياء");

        Assert.Equal("تسجيل جديد", title);
        Assert.Contains("سارة محمد", body);
        Assert.Contains("أساسيات الفيزياء", body);
    }

    [Fact]
    public void CertificateClaimed_ContainsNumber()
    {
        var (title, body) = NotificationTexts.CertificateClaimed("سارة", "فيزياء", "LMS-2026-ABCDEF");

        Assert.Contains("سارة", title);
        Assert.Contains("LMS-2026-ABCDEF", body);
    }

    [Fact]
    public void ReviewSubmitted_Named_ShowsStudentName()
    {
        var (title, body) = NotificationTexts.ReviewSubmitted("فيزياء", 4, "سارة محمد", "ممتاز", null);

        Assert.Contains("4/5", title);
        Assert.Contains("سارة محمد", body);
        Assert.Contains("ممتاز", body);
    }

    // الأهم: التقييم المجهول لا يسرّب أي اسم
    [Theory]
    [InlineData(null)]
    [InlineData("")]
    [InlineData("   ")]
    public void ReviewSubmitted_Anonymous_NeverContainsAName(string? name)
    {
        var (title, body) = NotificationTexts.ReviewSubmitted("فيزياء", 5, name, "جميل", "أمثلة أكثر");

        Assert.Contains("طالب مجهول", body);
        Assert.DoesNotContain("سارة", title + body);
    }

    [Fact]
    public void ReviewSubmitted_NoComment_OnlyShowsWho()
    {
        var (_, body) = NotificationTexts.ReviewSubmitted("فيزياء", 3, null, null, "  ");

        Assert.Equal("من طالب مجهول", body);
    }

    [Fact]
    public void ReviewSubmitted_PrefersLikedOverImprove()
    {
        var (_, body) = NotificationTexts.ReviewSubmitted("فيزياء", 5, null, "اعجبني", "تحسين");

        Assert.Contains("اعجبني", body);
        Assert.DoesNotContain("تحسين", body);
    }

    [Fact]
    public void ReviewSubmitted_UsesImprove_WhenNoLiked()
    {
        var (_, body) = NotificationTexts.ReviewSubmitted("فيزياء", 2, null, null, "محتاج أمثلة");

        Assert.Contains("محتاج أمثلة", body);
    }

    [Fact]
    public void ReviewSubmitted_LongComment_IsCutAndStaysUnder500()
    {
        var (_, body) = NotificationTexts.ReviewSubmitted("فيزياء", 5, "سارة", new string('أ', 2000), null);

        Assert.EndsWith("...", body);
        Assert.True(body.Length < 500);
    }

    [Fact]
    public void ReviewSubmitted_CollapsesWhitespace()
    {
        var (_, body) = NotificationTexts.ReviewSubmitted("فيزياء", 5, null, "سطر\n\nواحد   ", null);

        Assert.Equal("من طالب مجهول: سطر واحد", body);
    }
}