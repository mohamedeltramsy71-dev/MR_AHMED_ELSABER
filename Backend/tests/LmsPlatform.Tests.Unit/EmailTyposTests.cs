using LmsPlatform.Application.Common;
using LmsPlatform.Application.DTOs.Students;
using LmsPlatform.Application.Validators;
using Xunit;

namespace LmsPlatform.Tests.Unit;

public class EmailTyposTests
{
    [Theory]
    [InlineData("a@gamil.com", "a@gmail.com")]
    [InlineData("A@GAMIL.COM", "A@gmail.com")]
    [InlineData("x.y@gmial.com", "x.y@gmail.com")]
    [InlineData("s@hotmial.com", "s@hotmail.com")]
    [InlineData("s@yaho.com", "s@yahoo.com")]
    [InlineData("s@outlok.com", "s@outlook.com")]
    [InlineData("s@gmail.con", "s@gmail.com")]
    public void KnownTypos_AreSuggested(string input, string expected)
        => Assert.Equal(expected, EmailTypos.Suggest(input));

    [Theory]
    [InlineData("a@gmail.com")]
    [InlineData("a@company.com")]
    [InlineData("a@hotmail.com")]
    [InlineData("no-at-sign")]
    [InlineData("@gamil.com")]
    [InlineData("a@")]
    [InlineData("")]
    [InlineData(null)]
    public void CorrectOrInvalid_ReturnNull(string? input)
        => Assert.Null(EmailTypos.Suggest(input));

    private static CreateStudentRequest Student(string email) => new()
    {
        FullName = "طالب",
        UserName = "student1",
        Email = email,
        Password = "Temp#1234",
        LevelId = 1
    };

    [Fact]
    public void CreateValidator_RejectsTypoDomain()
        => Assert.False(new CreateStudentRequestValidator().Validate(Student("a@gamil.com")).IsValid);

    [Fact]
    public void CreateValidator_AcceptsGmail()
        => Assert.True(new CreateStudentRequestValidator().Validate(Student("a@gmail.com")).IsValid);

    [Fact]
    public void UpdateValidator_RejectsTypoDomain()
        => Assert.False(new UpdateStudentRequestValidator().Validate(
            new UpdateStudentRequest { FullName = "طالب", Email = "a@gmial.com" }).IsValid);
}