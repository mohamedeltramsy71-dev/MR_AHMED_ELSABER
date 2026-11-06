using LmsPlatform.Application.Common;
using LmsPlatform.Application.Common.Exceptions;
using LmsPlatform.Application.DTOs.Auth;
using LmsPlatform.Application.Interfaces;
using LmsPlatform.Application.Options;
using LmsPlatform.Domain.Entities;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Caching.Memory;
using Microsoft.Extensions.Options;

namespace LmsPlatform.Application.Services;

public class AuthService : IAuthService
{
    private const int MaxFailedAttempts = 5;
    private static readonly TimeSpan LockDuration = TimeSpan.FromMinutes(10);
    private static readonly PasswordHasher<User> Hasher = new();

    private readonly IAppDbContext _db;
    private readonly ITokenService _tokens;
    private readonly IDateTimeProvider _clock;
    private readonly ICurrentUser _current;
    private readonly IMemoryCache _cache;
    private readonly JwtOptions _jwt;

    public AuthService(IAppDbContext db, ITokenService tokens, IDateTimeProvider clock,
        ICurrentUser current, IMemoryCache cache, IOptions<JwtOptions> jwt)
    {
        _db = db;
        _tokens = tokens;
        _clock = clock;
        _current = current;
        _cache = cache;
        _jwt = jwt.Value;
    }

    public async Task<LoginResponse> LoginAsync(LoginRequest request, string? ip, CancellationToken ct = default)
    {
        var identifier = request.UserName.Trim().ToLowerInvariant();
        var key = $"login-fail:{identifier}";
        var now = _clock.UtcNow;

        EnsureNotLocked(key, now);

        var user = await FindByIdentifierAsync(identifier, ct);

        if (user == null || !VerifyPassword(user, request.Password))
        {
            RegisterFailure(key, now);
            throw new AppException(ErrorCodes.InvalidCredentials,
                "بيانات الدخول غير صحيحة", 401);
        }

        if (!user.IsActive)
            throw new ForbiddenException(ErrorCodes.AccountDisabled, "الحساب معطّل");

        _cache.Remove(key);
        user.LastLoginAt = now;

        return await IssueTokensAsync(user, ip, null, ct);
    }

    public async Task<LoginResponse> RefreshAsync(string refreshToken, string? ip, CancellationToken ct = default)
    {
        if (string.IsNullOrWhiteSpace(refreshToken)) throw InvalidSession();

        var hash = _tokens.Hash(refreshToken);
        var stored = await _db.RefreshTokens
            .Include(t => t.User).ThenInclude(u => u.Level)
            .FirstOrDefaultAsync(t => t.TokenHash == hash, ct);

        if (stored == null) throw InvalidSession();

        var now = _clock.UtcNow;

        // استخدام توكن تم سحبه من قبل = اشتباه سرقة، نسحب كل جلسات المستخدم
        if (stored.RevokedAt != null)
        {
            await RevokeAllAsync(stored.UserId, now, ct);
            await _db.SaveChangesAsync(ct);
            throw InvalidSession();
        }

        if (stored.ExpiresAt <= now || !stored.User.IsActive) throw InvalidSession();

        return await IssueTokensAsync(stored.User, ip, stored, ct);
    }

    public async Task LogoutAsync(string refreshToken, CancellationToken ct = default)
    {
        if (string.IsNullOrWhiteSpace(refreshToken)) return;

        var hash = _tokens.Hash(refreshToken);
        var userId = _current.UserId;
        var stored = await _db.RefreshTokens
            .FirstOrDefaultAsync(t => t.TokenHash == hash && t.UserId == userId && t.RevokedAt == null, ct);

        if (stored == null) return;

        stored.RevokedAt = _clock.UtcNow;
        await _db.SaveChangesAsync(ct);
    }

    public async Task<UserDto> GetMeAsync(CancellationToken ct = default)
    {
        var userId = _current.UserId;
        var user = await _db.Users.AsNoTracking().Include(u => u.Level)
            .FirstOrDefaultAsync(u => u.Id == userId, ct)
            ?? throw new NotFoundException("المستخدم غير موجود");

        return ToDto(user);
    }

    public async Task<LoginResponse> ChangePasswordAsync(ChangePasswordRequest request, string? ip, CancellationToken ct = default)
    {
        var userId = _current.UserId;
        var key = $"pwd-fail:{userId}";
        var now = _clock.UtcNow;

        EnsureNotLocked(key, now);

        var user = await _db.Users.Include(u => u.Level)
            .FirstOrDefaultAsync(u => u.Id == userId, ct)
            ?? throw new NotFoundException("المستخدم غير موجود");

        if (!VerifyPassword(user, request.CurrentPassword))
        {
            RegisterFailure(key, now);
            throw new ValidationFailedException("currentPassword", "كلمة المرور الحالية غير صحيحة");
        }

        _cache.Remove(key);

        user.PasswordHash = Hasher.HashPassword(user, request.NewPassword);
        user.MustChangePassword = false;

        // سحب كل الجلسات القديمة ثم إصدار جلسة جديدة لهذا الجهاز
        await RevokeAllAsync(user.Id, now, ct);

        return await IssueTokensAsync(user, ip, null, ct);
    }

    // ---------- Helpers ----------

    // اسم المستخدم أو الإيميل (اسم المستخدم لا يحتوي @ حسب قواعد التحقق)
    // اسم المستخدم أو الإيميل (اسم المستخدم لا يحتوي @ حسب قواعد التحقق)
    private async Task<User?> FindByIdentifierAsync(string identifier, CancellationToken ct)
    {
        if (!identifier.Contains('@'))
            return await _db.Users.Include(u => u.Level)
                .FirstOrDefaultAsync(u => u.UserName == identifier, ct);

        var matches = await _db.Users.Include(u => u.Level)
            .Where(u => u.Email == identifier)
            .OrderBy(u => u.Id)
            .Take(2)
            .ToListAsync(ct);

        if (matches.Count > 1)
            throw new ValidationFailedException("userName",
                "هذا الإيميل مرتبط بأكثر من حساب، سجّل الدخول باسم المستخدم");

        return matches.FirstOrDefault();
    }

    private async Task<LoginResponse> IssueTokensAsync(User user, string? ip, RefreshToken? rotateFrom, CancellationToken ct)
    {
        var now = _clock.UtcNow;
        var (access, expires) = _tokens.CreateAccessToken(user);
        var refresh = _tokens.GenerateRefreshToken();
        var refreshHash = _tokens.Hash(refresh);

        _db.RefreshTokens.Add(new RefreshToken
        {
            UserId = user.Id,
            TokenHash = refreshHash,
            CreatedAt = now,
            ExpiresAt = now.AddDays(_jwt.RefreshTokenDays),
            CreatedByIp = ip
        });

        if (rotateFrom != null)
        {
            rotateFrom.RevokedAt = now;
            rotateFrom.ReplacedByTokenHash = refreshHash;
        }

        await _db.SaveChangesAsync(ct);

        return new LoginResponse
        {
            AccessToken = access,
            RefreshToken = refresh,
            ExpiresAt = expires,
            User = ToDto(user)
        };
    }

    private async Task RevokeAllAsync(int userId, DateTime now, CancellationToken ct)
    {
        var active = await _db.RefreshTokens
            .Where(t => t.UserId == userId && t.RevokedAt == null)
            .ToListAsync(ct);

        foreach (var t in active) t.RevokedAt = now;
    }

    private static bool VerifyPassword(User user, string password)
    {
        var result = Hasher.VerifyHashedPassword(user, user.PasswordHash, password);
        return result != PasswordVerificationResult.Failed;
    }

    private void EnsureNotLocked(string key, DateTime now)
    {
        if (_cache.TryGetValue(key, out LoginAttempt? attempt) && attempt?.LockedUntil > now)
        {
            throw new AppException(ErrorCodes.AccountLocked,
                "تم قفل المحاولات مؤقتًا بسبب محاولات فاشلة، حاول لاحقًا", 403,
                new Dictionary<string, object?>
                {
                    ["retryAfterSeconds"] = (int)(attempt.LockedUntil!.Value - now).TotalSeconds
                });
        }
    }

    private void RegisterFailure(string key, DateTime now)
    {
        var attempt = _cache.TryGetValue(key, out LoginAttempt? existing) && existing != null
            ? existing
            : new LoginAttempt();

        attempt.Count++;
        if (attempt.Count >= MaxFailedAttempts)
            attempt.LockedUntil = now.Add(LockDuration);

        _cache.Set(key, attempt, LockDuration);
    }

    private static AppException InvalidSession()
        => new(ErrorCodes.InvalidCredentials, "الجلسة غير صالحة، سجّل الدخول مرة أخرى", 401);

    private static UserDto ToDto(User u) => new()
    {
        Id = u.Id,
        FullName = u.FullName,
        UserName = u.UserName,
        Email = u.Email,
        Role = u.Role,
        LevelId = u.LevelId,
        LevelName = u.Level?.Name,
        MustChangePassword = u.MustChangePassword,
        AvatarUrl = u.AvatarUrl
    };

    private sealed class LoginAttempt
    {
        public int Count { get; set; }
        public DateTime? LockedUntil { get; set; }
    }
}