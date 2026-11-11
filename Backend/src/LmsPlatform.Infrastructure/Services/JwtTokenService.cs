using System.IdentityModel.Tokens.Jwt;
using System.Security.Claims;
using System.Security.Cryptography;
using System.Text;
using LmsPlatform.Application.Common;
using LmsPlatform.Application.Interfaces;
using LmsPlatform.Application.Options;
using LmsPlatform.Domain.Entities;
using Microsoft.Extensions.Options;
using Microsoft.IdentityModel.Tokens;

namespace LmsPlatform.Infrastructure.Services;

public class JwtTokenService : ITokenService
{
    private readonly JwtOptions _opt;
    private readonly IDateTimeProvider _clock;

    public JwtTokenService(IOptions<JwtOptions> opt, IDateTimeProvider clock)
    {
        _opt = opt.Value;
        _clock = clock;
    }

    public (string Token, DateTime ExpiresAt) CreateAccessToken(User user)
    {
        var now = _clock.UtcNow;
        var expires = now.AddMinutes(_opt.AccessTokenMinutes);

        var claims = new List<Claim>
        {
            new(JwtRegisteredClaimNames.Sub, user.Id.ToString()),
            new(ClaimTypes.NameIdentifier, user.Id.ToString()),
            new(ClaimTypes.Name, user.UserName),
            new(ClaimTypes.Role, user.Role.ToString()),
            new(JwtRegisteredClaimNames.Jti, Guid.NewGuid().ToString())
        };

        // من عليه تغيير كلمة المرور لا يصل إلا لمسارات التغيير (يفرضها MustChangePasswordMiddleware)
        if (user.MustChangePassword)
            claims.Add(new Claim(PasswordChangeGate.ClaimType, "true"));

        var key = new SymmetricSecurityKey(Encoding.UTF8.GetBytes(_opt.Key));
        var creds = new SigningCredentials(key, SecurityAlgorithms.HmacSha256);

        var token = new JwtSecurityToken(
            issuer: _opt.Issuer,
            audience: _opt.Audience,
            claims: claims,
            notBefore: now,
            expires: expires,
            signingCredentials: creds);

        return (new JwtSecurityTokenHandler().WriteToken(token), expires);
    }

    public string GenerateRefreshToken()
        => Convert.ToBase64String(RandomNumberGenerator.GetBytes(64));

    public string Hash(string token)
        => Convert.ToHexString(SHA256.HashData(Encoding.UTF8.GetBytes(token)));
}