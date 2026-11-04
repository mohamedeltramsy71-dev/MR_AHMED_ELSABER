using LmsPlatform.Application.Common;
using Xunit;

namespace LmsPlatform.Tests.Unit;

public class NoteTextsTests
{
    [Fact]
    public void Requested_MentionsStudentCourseAndMessage()
    {
        var (title, body) = NoteTexts.Requested("سارة", "فيزياء", "محتاجة ملخص");

        Assert.Contains("سارة", title);
        Assert.Contains("فيزياء", body);
        Assert.Contains("محتاجة ملخص", body);
    }

    [Fact]
    public void Requested_WithoutMessage_OnlyCourse()
    {
        var (_, body) = NoteTexts.Requested("سارة", "فيزياء", "   ");

        Assert.Equal("كورس فيزياء", body);
    }

    [Fact]
    public void Requested_LongMessage_IsCut()
    {
        var (_, body) = NoteTexts.Requested("سارة", "فيزياء", new string('أ', 1000));

        Assert.EndsWith("...", body);
        Assert.True(body.Length < 500);
    }

    [Fact]
    public void Delivered_UsesReply_OrDefault()
    {
        Assert.Contains("تفضل المذكرة", NoteTexts.Delivered("فيزياء", "تفضل المذكرة").Body);
        Assert.Contains("مذكراتي", NoteTexts.Delivered("فيزياء", null).Body);
        Assert.Contains("فيزياء", NoteTexts.Delivered("فيزياء", null).Title);
    }

    [Fact]
    public void Rejected_UsesReply_OrDefault()
    {
        Assert.Contains("غير متاحة", NoteTexts.Rejected("فيزياء", "غير متاحة حاليًا").Body);
        Assert.Contains("لم يتم تسليم", NoteTexts.Rejected("فيزياء", "").Body);
    }

    [Fact]
    public void DeliveredEmail_Attached_ListsFileNames()
    {
        var body = NoteTexts.DeliveredEmailBody("بالتوفيق", new[] { "a.pdf", "b.pdf" }, attached: true);

        Assert.Contains("بالتوفيق", body);
        Assert.Contains("a.pdf، b.pdf", body);
    }

    [Fact]
    public void DeliveredEmail_NotAttached_PointsToTheWebsite()
    {
        var body = NoteTexts.DeliveredEmailBody(null, new[] { "big.zip" }, attached: false);

        Assert.DoesNotContain("big.zip", body);
        Assert.Contains("بعد تسجيل الدخول", body);
    }
}