using LmsPlatform.Domain.Entities;

namespace LmsPlatform.Application.Interfaces;

public interface ITokenService
{
    (string Token, DateTime ExpiresAt) CreateAccessToken(User user);
    string GenerateRefreshToken();
    string Hash(string token);
}