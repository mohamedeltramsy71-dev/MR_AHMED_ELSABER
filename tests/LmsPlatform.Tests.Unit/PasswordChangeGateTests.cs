using LmsPlatform.Application.Common;
using Xunit;

namespace LmsPlatform.Tests.Unit;

public class PasswordChangeGateTests
{
    [Theory]
    [InlineData("/api/auth/change-password")]
    [InlineData("/api/auth/me")]
    [InlineData("/api/auth/logout")]
    [InlineData("/api/auth/refresh")]
    [InlineData("/API/AUTH/CHANGE-PASSWORD")]   // غير حساس لحالة الأحرف
    [InlineData("/api/auth/me/")]               // شرطة أخيرة
    public void AllowedPaths_PassTheGate(string path)
        => Assert.True(PasswordChangeGate.IsAllowed(path));

    [Theory]
    [InlineData("/api/student/explore")]
    [InlineData("/api/student/courses/1/learn")]
    [InlineData("/api/courses")]
    [InlineData("/api/students")]
    [InlineData("/api/chat/conversations")]
    [InlineData("/api/notifications")]
    [InlineData("/api/profile")]
    [InlineData("/api/auth/login/extra")]
    [InlineData("/api/auth/me/../students")]
    [InlineData("/api//auth/me")]               // أي شكل غريب يُرفض (الأمان أولًا)
    [InlineData("/hubs/app")]
    [InlineData("/hubs/app/negotiate")]
    public void OtherApiAndHubPaths_AreBlocked(string path)
        => Assert.False(PasswordChangeGate.IsAllowed(path));

    [Theory]
    [InlineData("/health")]
    [InlineData("/uploads/courses/a.jpg")]
    [InlineData("/swagger/index.html")]
    [InlineData("/")]
    [InlineData("")]
    [InlineData(null)]
    public void NonGuardedPaths_AreNotTouched(string? path)
        => Assert.True(PasswordChangeGate.IsAllowed(path));

    [Fact]
    public void ClaimAndErrorCode_AreStable()
    {
        Assert.Equal("must_change_password", PasswordChangeGate.ClaimType);
        Assert.Equal("PASSWORD_CHANGE_REQUIRED", PasswordChangeGate.ErrorCode);
    }
}