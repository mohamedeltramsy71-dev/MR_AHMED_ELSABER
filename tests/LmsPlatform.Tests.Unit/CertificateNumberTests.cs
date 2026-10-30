using LmsPlatform.Application.Common;
using Xunit;

namespace LmsPlatform.Tests.Unit;

public class CertificateNumberTests
{
    [Fact]
    public void Generate_MatchesFormat()
    {
        for (var i = 0; i < 2000; i++)
        {
            var n = CertificateNumber.Generate(2026);

            Assert.StartsWith("LMS-2026-", n);
            Assert.Equal(15, n.Length);
            Assert.True(CertificateNumber.IsValidFormat(n), n);
        }
    }

    [Fact]
    public void Generate_ProducesVariedNumbers()
    {
        var all = Enumerable.Range(0, 500).Select(_ => CertificateNumber.Generate(2026)).ToHashSet();
        Assert.True(all.Count > 495);
    }

    [Theory]
    [InlineData("lms-2026-ab3k9z", "LMS-2026-AB3K9Z")]
    [InlineData("  LMS-2026-AB3K9Z  ", "LMS-2026-AB3K9Z")]
    [InlineData("", "")]
    [InlineData(null, "")]
    public void Normalize_TrimsAndUppercases(string? input, string expected)
        => Assert.Equal(expected, CertificateNumber.Normalize(input));

    [Theory]
    [InlineData("LMS-2026-AB3K9Z", true)]
    [InlineData("LMS-2026-AB3K9", false)]       // قصير
    [InlineData("LMS-2026-AB3K9ZZ", false)]     // طويل
    [InlineData("LMS-26-AB3K9Z", false)]        // سنة ناقصة
    [InlineData("LMS-2026-AB3K90", false)]      // فيه 0
    [InlineData("LMS-2026-AB3KOZ", false)]      // فيه O
    [InlineData("LMS-2026-ab3k9z", false)]      // لم يُنظَّف
    [InlineData("XXX-2026-AB3K9Z", false)]
    [InlineData(null, false)]
    public void IsValidFormat_Checks(string? input, bool expected)
        => Assert.Equal(expected, CertificateNumber.IsValidFormat(input));
}