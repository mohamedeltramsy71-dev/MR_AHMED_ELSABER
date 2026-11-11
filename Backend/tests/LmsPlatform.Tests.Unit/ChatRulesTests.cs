using LmsPlatform.Application.Common;
using LmsPlatform.Application.DTOs.Chat;
using LmsPlatform.Application.Validators;
using Xunit;

namespace LmsPlatform.Tests.Unit;

public class ChatRulesTests
{
    [Fact]
    public void Preview_ShortText_IsUnchanged()
        => Assert.Equal("السلام عليكم", ChatRules.Preview("السلام عليكم", null));

    [Fact]
    public void Preview_CollapsesWhitespaceAndNewlines()
                => Assert.Equal("سطر واحد و سطر اتنين", ChatRules.Preview("  سطر   واحد\n\nو\tسطر اتنين  ", null));

    [Fact]
    public void Preview_LongText_IsTruncatedTo200WithEllipsis()
    {
        var p = ChatRules.Preview(new string('أ', 500), null);

        Assert.Equal(200, p.Length);
        Assert.EndsWith("...", p);
    }

    [Fact]
    public void Preview_ExactlyAtLimit_IsNotTruncated()
    {
        var text = new string('ب', 200);
        Assert.Equal(text, ChatRules.Preview(text, null));
    }

    [Fact]
    public void Preview_AttachmentOnly_ShowsFileName()
        => Assert.Equal("مرفق: ملخص.pdf", ChatRules.Preview("", "ملخص.pdf"));

    [Fact]
    public void Preview_TextWithAttachment_PrefersText()
        => Assert.Equal("اتفضل", ChatRules.Preview("اتفضل", "ملخص.pdf"));

    [Fact]
    public void Preview_NothingAtAll_IsEmpty()
        => Assert.Equal(string.Empty, ChatRules.Preview(null, null));

    // ---- التحقق من الرسالة ----
    private static readonly SendMessageRequestValidator Validator = new();

    [Fact]
    public void Message_Normal_Valid()
        => Assert.True(Validator.Validate(new SendMessageRequest { Content = "مرحبا" }).IsValid);

    [Fact]
    public void Message_Empty_Invalid()
        => Assert.False(Validator.Validate(new SendMessageRequest { Content = "" }).IsValid);

    [Fact]
    public void Message_WhitespaceOnly_Invalid()
        => Assert.False(Validator.Validate(new SendMessageRequest { Content = "   \n  " }).IsValid);

    [Fact]
    public void Message_At4000_Valid()
        => Assert.True(Validator.Validate(new SendMessageRequest { Content = new string('أ', 4000) }).IsValid);

    [Fact]
    public void Message_Over4000_Invalid()
        => Assert.False(Validator.Validate(new SendMessageRequest { Content = new string('أ', 4001) }).IsValid);
}