using LmsPlatform.Application.Common;
using Xunit;

namespace LmsPlatform.Tests.Unit;

public class CourseCodeTests
{
    [Fact]
    public void Generate_ReturnsEightCharsFromAllowedAlphabet()
    {
        for (var i = 0; i < 2000; i++)
        {
            var code = CourseCode.Generate();

            Assert.Equal(8, code.Length);
            Assert.All(code, c => Assert.Contains(c, CourseCode.Alphabet));
            Assert.True(CourseCode.IsValidFormat(code));
        }
    }

    [Fact]
    public void Alphabet_ExcludesAmbiguousCharacters()
    {
        foreach (var c in "0O1I")
            Assert.DoesNotContain(c, CourseCode.Alphabet);
    }

    [Fact]
    public void Generate_ProducesVariedCodes()
    {
        var codes = Enumerable.Range(0, 500).Select(_ => CourseCode.Generate()).ToHashSet();
        Assert.True(codes.Count > 495);
    }

    [Theory]
    [InlineData("k7m2-9qxp", "K7M29QXP")]
    [InlineData("  K7M2 9QXP ", "K7M29QXP")]
    [InlineData("k7m29qxp", "K7M29QXP")]
    [InlineData("K7M2-9Q XP", "K7M29QXP")]
    [InlineData("", "")]
    [InlineData(null, "")]
    public void Normalize_CleansInput(string? input, string expected)
        => Assert.Equal(expected, CourseCode.Normalize(input));

    [Theory]
    [InlineData("K7M29QXP", true)]
    [InlineData("K7M29QX", false)]      // قصير
    [InlineData("K7M29QXPA", false)]    // طويل
    [InlineData("K7M29QX0", false)]     // فيه 0
    [InlineData("K7M29QXO", false)]     // فيه O
    [InlineData("k7m29qxp", false)]     // لم يُنظَّف
    [InlineData(null, false)]
    public void IsValidFormat_ChecksLengthAndAlphabet(string? code, bool expected)
        => Assert.Equal(expected, CourseCode.IsValidFormat(code));

    [Fact]
    public void Format_InsertsDash()
        => Assert.Equal("K7M2-9QXP", CourseCode.Format("K7M29QXP"));
}