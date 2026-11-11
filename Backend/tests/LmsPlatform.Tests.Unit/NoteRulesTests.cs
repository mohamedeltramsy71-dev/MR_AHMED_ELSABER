using LmsPlatform.Application.Common;
using LmsPlatform.Application.DTOs.Notes;
using LmsPlatform.Application.Validators;
using Xunit;

namespace LmsPlatform.Tests.Unit;

public class NoteRulesTests
{
    private const long MB = 1024 * 1024;

    [Theory]
    [InlineData(0, false)]            // لا ملفات
    [InlineData(1, true)]
    [InlineData(5 * MB, true)]
    [InlineData(10 * MB - 1, true)]
    [InlineData(10 * MB, false)]      // "أقل من 10MB" يعني بدون الحد نفسه
    [InlineData(25 * MB, false)]
    public void ShouldAttach_OnlyUnderTenMegabytes(long bytes, bool expected)
        => Assert.Equal(expected, NoteRules.ShouldAttach(bytes));

    [Fact]
    public void Limits_MatchTheSpec()
    {
        Assert.Equal(5, NoteRules.MaxFiles);
        Assert.Equal(1000, NoteRules.MaxTextLength);
    }

    // ---- الـ Validators ----
    [Fact]
    public void Create_Valid()
        => Assert.True(new CreateNoteRequestValidator().Validate(new CreateNoteRequest { CourseId = 1, Message = "محتاج مذكرة" }).IsValid);

    [Fact]
    public void Create_MessageIsOptional()
        => Assert.True(new CreateNoteRequestValidator().Validate(new CreateNoteRequest { CourseId = 1 }).IsValid);

    [Theory]
    [InlineData(0)]
    [InlineData(-3)]
    public void Create_BadCourse_Invalid(int id)
        => Assert.False(new CreateNoteRequestValidator().Validate(new CreateNoteRequest { CourseId = id }).IsValid);

    [Fact]
    public void Create_MessageOver1000_Invalid()
        => Assert.False(new CreateNoteRequestValidator().Validate(
            new CreateNoteRequest { CourseId = 1, Message = new string('أ', 1001) }).IsValid);

    [Fact]
    public void Create_MessageAt1000_Valid()
        => Assert.True(new CreateNoteRequestValidator().Validate(
            new CreateNoteRequest { CourseId = 1, Message = new string('أ', 1000) }).IsValid);

    [Fact]
    public void Deliver_ReplyOver1000_Invalid()
        => Assert.False(new DeliverNoteRequestValidator().Validate(
            new DeliverNoteRequest { Reply = new string('أ', 1001) }).IsValid);

    [Fact]
    public void Deliver_NoReply_Valid()
        => Assert.True(new DeliverNoteRequestValidator().Validate(new DeliverNoteRequest()).IsValid);

    [Fact]
    public void Reject_ReplyOver1000_Invalid()
        => Assert.False(new RejectNoteRequestValidator().Validate(
            new RejectNoteRequest { Reply = new string('أ', 1001) }).IsValid);
}