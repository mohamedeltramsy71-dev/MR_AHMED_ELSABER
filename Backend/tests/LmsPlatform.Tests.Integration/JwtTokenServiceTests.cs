using System.IdentityModel.Tokens.Jwt;
using LmsPlatform.Application.Common;
using LmsPlatform.Application.Interfaces;
using LmsPlatform.Application.Options;
using LmsPlatform.Domain.Entities;
using LmsPlatform.Domain.Enums;
using LmsPlatform.Infrastructure.Services;
using Xunit;

namespace LmsPlatform.Tests.Integration;

public class JwtTokenServiceTests
{
    private sealed class FixedClock : IDateTimeProvider
    {
        public DateTime UtcNow => new(2026, 11, 5, 12, 0, 0, DateTimeKind.Utc);
    }

    private static JwtTokenService Create()
        => new(Microsoft.Extensions.Options.Options.Create(new JwtOptions
        {
            Issuer = "issuer",
            Audience = "audience",
            Key = new string('k', 48),
            AccessTokenMinutes = 30
        }), new FixedClock());

    private static User UserWith(bool mustChange) => new()
    {
        Id = 5,
        UserName = "sara",
        Role = UserRole.Student,
        MustChangePassword = mustChange
    };

    private static JwtSecurityToken Read(string token) => new JwtSecurityTokenHandler().ReadJwtToken(token);

    [Fact]
    public void MustChangePassword_AddsTheGateClaim()
    {
        var (token, _) = Create().CreateAccessToken(UserWith(true));

        Assert.Contains(Read(token).Claims,
            c => c.Type == PasswordChangeGate.ClaimType && c.Value == "true");
    }

    [Fact]
    public void NormalUser_HasNoGateClaim()
    {
        var (token, _) = Create().CreateAccessToken(UserWith(false));

        Assert.DoesNotContain(Read(token).Claims, c => c.Type == PasswordChangeGate.ClaimType);
    }

    [Fact]
    public void Token_ExpiresAfterConfiguredMinutes()
    {
        var (_, expires) = Create().CreateAccessToken(UserWith(false));

        Assert.Equal(new DateTime(2026, 11, 5, 12, 30, 0, DateTimeKind.Utc), expires);
    }

    [Fact]
    public void RefreshTokens_AreRandomAndHashedConsistently()
    {
        var s = Create();
        var a = s.GenerateRefreshToken();
        var b = s.GenerateRefreshToken();

        Assert.NotEqual(a, b);
        Assert.Equal(s.Hash(a), s.Hash(a));
        Assert.NotEqual(s.Hash(a), s.Hash(b));
        Assert.DoesNotContain(a, s.Hash(a));
    }
}