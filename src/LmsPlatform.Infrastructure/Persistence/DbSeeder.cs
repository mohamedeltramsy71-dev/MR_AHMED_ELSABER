using LmsPlatform.Application.Options;
using LmsPlatform.Domain.Entities;
using LmsPlatform.Domain.Enums;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;

namespace LmsPlatform.Infrastructure.Persistence;

public class DbSeeder
{
    private readonly AppDbContext _db;
    private readonly SeedOptions _seed;
    private readonly StorageOptions _storage;
    private readonly ILogger<DbSeeder> _logger;

    public DbSeeder(AppDbContext db, IOptions<SeedOptions> seed,
        IOptions<StorageOptions> storage, ILogger<DbSeeder> logger)
    {
        _db = db;
        _seed = seed.Value;
        _storage = storage.Value;
        _logger = logger;
    }

    public async Task SeedAsync(string contentRoot, CancellationToken ct = default)
    {
        await SeedLevelsAsync(ct);
        await SeedTeacherAsync(ct);
        CreateFolders(contentRoot);
    }

    private async Task SeedLevelsAsync(CancellationToken ct)
    {
        if (await _db.Levels.AnyAsync(ct)) return;

        _db.Levels.AddRange(
            new Level { Name = "المستوى الأول", SortOrder = 1 },
            new Level { Name = "المستوى الثاني", SortOrder = 2 },
            new Level { Name = "المستوى الثالث", SortOrder = 3 });

        await _db.SaveChangesAsync(ct);
        _logger.LogInformation("Default levels seeded");
    }

    private async Task SeedTeacherAsync(CancellationToken ct)
    {
        if (await _db.Users.IgnoreQueryFilters().AnyAsync(u => u.Role == UserRole.Teacher, ct))
            return;

        var teacher = new User
        {
            FullName = _seed.TeacherFullName,
            UserName = _seed.TeacherUserName.ToLowerInvariant(),
            Email = _seed.TeacherEmail,
            Role = UserRole.Teacher,
            IsActive = true,
            MustChangePassword = true
        };
        teacher.PasswordHash = new PasswordHasher<User>().HashPassword(teacher, _seed.TeacherPassword);

        _db.Users.Add(teacher);
        await _db.SaveChangesAsync(ct);
        _logger.LogInformation("Teacher account seeded: {UserName}", teacher.UserName);
    }

    private void CreateFolders(string contentRoot)
    {
        var publicRoot = Path.Combine(contentRoot, _storage.PublicRoot);
        var privateRoot = Path.Combine(contentRoot, _storage.PrivateRoot);

        Directory.CreateDirectory(Path.Combine(publicRoot, "courses"));
        Directory.CreateDirectory(Path.Combine(publicRoot, "avatars"));
        foreach (var sub in new[] { "lessons", "chat", "notes", "certificates" })
            Directory.CreateDirectory(Path.Combine(privateRoot, sub));
    }
}