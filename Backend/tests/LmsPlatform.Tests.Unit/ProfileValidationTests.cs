using LmsPlatform.Application.DTOs.Profile;
using LmsPlatform.Application.Validators;
using Xunit;

namespace LmsPlatform.Tests.Unit;

public class ProfileValidationTests
{
    private static readonly UpdateProfileRequestValidator Validator = new();

    [Fact]
    public void NameOnly_Valid()
        => Assert.True(Validator.Validate(new UpdateProfileRequest { FullName = "سارة محمد" }).IsValid);

    [Fact]
    public void Full_Valid()
        => Assert.True(Validator.Validate(new UpdateProfileRequest
        {
            FullName = "سارة محمد",
            Phone = "+201012345678",
            Email = "sara@gmail.com"
        }).IsValid);

    [Theory]
    [InlineData("")]
    [InlineData("أ")]
    public void ShortOrEmptyName_Invalid(string name)
        => Assert.False(Validator.Validate(new UpdateProfileRequest { FullName = name }).IsValid);

    [Fact]
    public void NameOver150_Invalid()
        => Assert.False(Validator.Validate(new UpdateProfileRequest { FullName = new string('أ', 151) }).IsValid);

    [Theory]
    [InlineData("abc123")]
    [InlineData("12345")]       // قصير
    [InlineData("0101-234-567")]
    public void BadPhone_Invalid(string phone)
        => Assert.False(Validator.Validate(new UpdateProfileRequest { FullName = "سارة", Phone = phone }).IsValid);

    [Theory]
    [InlineData("not-an-email")]
    [InlineData("a@gamil.com")]     // خطأ إملائي شائع
    [InlineData("a@gmial.com")]
    public void BadOrTypoEmail_Invalid(string email)
        => Assert.False(Validator.Validate(new UpdateProfileRequest { FullName = "سارة", Email = email }).IsValid);

    [Fact]
    public void NoEmail_Valid()
        => Assert.True(Validator.Validate(new UpdateProfileRequest { FullName = "سارة", Email = null }).IsValid);
}