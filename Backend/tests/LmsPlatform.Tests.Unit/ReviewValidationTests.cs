using LmsPlatform.Application.Common;
using LmsPlatform.Application.DTOs.Reviews;
using LmsPlatform.Application.Validators;
using Xunit;

namespace LmsPlatform.Tests.Unit;

public class ReviewValidationTests
{
    private static readonly UpsertReviewRequestValidator Validator = new();

    [Fact]
    public void MinimalReview_Valid()
        => Assert.True(Validator.Validate(new UpsertReviewRequest { Rating = 5 }).IsValid);

    [Fact]
    public void FullReview_Valid()
        => Assert.True(Validator.Validate(new UpsertReviewRequest
        {
            Rating = 4,
            ContentRating = 5,
            ExplanationRating = 3,
            LikedText = "ممتاز",
            ImproveText = "أمثلة أكثر",
            WouldRecommend = true,
            IsAnonymous = true
        }).IsValid);

    [Theory]
    [InlineData(0)]
    [InlineData(6)]
    [InlineData(-1)]
    public void Rating_OutOfRange_Invalid(int rating)
        => Assert.False(Validator.Validate(new UpsertReviewRequest { Rating = rating }).IsValid);

    [Theory]
    [InlineData(0)]
    [InlineData(6)]
    public void SubRatings_OutOfRange_Invalid(int value)
    {
        Assert.False(Validator.Validate(new UpsertReviewRequest { Rating = 3, ContentRating = value }).IsValid);
        Assert.False(Validator.Validate(new UpsertReviewRequest { Rating = 3, ExplanationRating = value }).IsValid);
    }

    [Fact]
    public void TextOver2000_Invalid()
    {
        var longText = new string('أ', 2001);

        Assert.False(Validator.Validate(new UpsertReviewRequest { Rating = 3, LikedText = longText }).IsValid);
        Assert.False(Validator.Validate(new UpsertReviewRequest { Rating = 3, ImproveText = longText }).IsValid);
    }

    [Theory]
    [InlineData("<b>رائع</b>", "رائع")]
    [InlineData("<script>alert(1)</script>جميل", "alert(1)جميل")]
    [InlineData("  نص عادي  ", "نص عادي")]
    [InlineData(null, "")]
    public void StripTags_RemovesMarkup(string? input, string expected)
        => Assert.Equal(expected, HtmlText.StripTags(input));
}