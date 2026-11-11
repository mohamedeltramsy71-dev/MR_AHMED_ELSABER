using LmsPlatform.Application.Common;
using LmsPlatform.Application.Common.Exceptions;
using LmsPlatform.Application.DTOs.Profile;
using LmsPlatform.Application.Interfaces;
using Microsoft.EntityFrameworkCore;

namespace LmsPlatform.Application.Services;

public class ProfileService : IProfileService
{
    private readonly IAppDbContext _db;
    private readonly ICurrentUser _current;
    private readonly IFileStorage _storage;

    public ProfileService(IAppDbContext db, ICurrentUser current, IFileStorage storage)
    {
        _db = db;
        _current = current;
        _storage = storage;
    }

    public async Task<ProfileDto> GetAsync(CancellationToken ct = default)
    {
        var uid = _current.UserId;

        return await _db.Users.AsNoTracking()
            .Where(u => u.Id == uid)
            .Select(u => new ProfileDto
            {
                Id = u.Id,
                FullName = u.FullName,
                UserName = u.UserName,
                Email = u.Email,
                Phone = u.Phone,
                AvatarUrl = u.AvatarUrl,
                Role = u.Role,
                LevelName = u.Level == null ? null : u.Level.Name,
                CreatedAt = u.CreatedAt
            })
            .FirstOrDefaultAsync(ct)
            ?? throw new NotFoundException("المستخدم غير موجود");
    }

    public async Task<ProfileDto> UpdateAsync(UpdateProfileRequest r, CancellationToken ct = default)
    {
        var user = await _db.Users.FirstOrDefaultAsync(u => u.Id == _current.UserId, ct)
            ?? throw new NotFoundException("المستخدم غير موجود");

        var newEmail = string.IsNullOrWhiteSpace(r.Email) ? null : r.Email.Trim();

        if (newEmail is not null)
        {
            if (_current.IsTeacher)
            {
                user.Email = newEmail;
            }
            else if (!string.Equals(newEmail, user.Email, StringComparison.OrdinalIgnoreCase))
            {
                // الطالب لا يغيّر إيميله بنفسه (إرساله بنفس القيمة مقبول)
                throw new ValidationFailedException("email", "الإيميل يغيّره المدرس فقط");
            }
        }

        user.FullName = r.FullName.Trim();
        user.Phone = string.IsNullOrWhiteSpace(r.Phone) ? null : r.Phone.Trim();
        await _db.SaveChangesAsync(ct);

        return await GetAsync(ct);
    }

    public async Task<string> SetAvatarAsync(Stream file, string fileName, string? contentType,
        CancellationToken ct = default)
    {
        var user = await _db.Users.FirstOrDefaultAsync(u => u.Id == _current.UserId, ct)
            ?? throw new NotFoundException("المستخدم غير موجود");

        var stored = await _storage.SaveAsync(file, FileKind.Avatar, fileName, contentType, ct);
        var old = user.AvatarUrl;

        user.AvatarUrl = stored.Path;

        try
        {
            await _db.SaveChangesAsync(ct);
        }
        catch
        {
            await _storage.DeleteAsync(stored.Path, CancellationToken.None);
            throw;
        }

        // الصورة القديمة تُحذف (لو كانت مرفوعة عندنا)
        if (!string.IsNullOrEmpty(old) && old.StartsWith("/uploads/", StringComparison.OrdinalIgnoreCase))
            await _storage.DeleteAsync(old, ct);

        return stored.Path;
    }
}