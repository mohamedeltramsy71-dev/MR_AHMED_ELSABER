using LmsPlatform.Application.Common;
using Xunit;

namespace LmsPlatform.Tests.Unit;

public class HtmlPlainTextTests
{
    [Fact]
    public void RemovesStyleAndTags_DecodesEntities()
        => Assert.Equal("عنوان\nنص & أكتر",
            HtmlText.ToPlainText("<style>a{color:red}</style><h2>عنوان</h2><p>نص &amp; أكتر</p>"));

    [Fact]
    public void BrBecomesNewline()
        => Assert.Equal("سطر1\nسطر2", HtmlText.ToPlainText("سطر1<br>سطر2"));

    [Fact]
    public void KeepsLinksVisibleAsText()
        => Assert.Contains("https://x.com/a",
            HtmlText.ToPlainText("<p><a href=\"https://x.com/a\">زر</a></p><p>افتح: https://x.com/a</p>"));

    [Fact]
    public void CollapsesWhitespace()
        => Assert.Equal("أ ب", HtmlText.ToPlainText("  أ    ب  "));

    [Fact]
    public void NullIsEmpty()
        => Assert.Equal(string.Empty, HtmlText.ToPlainText(null));

    [Fact]
    public void ScriptContentIsDropped()
        => Assert.DoesNotContain("alert", HtmlText.ToPlainText("<script>alert(1)</script>نص"));
}