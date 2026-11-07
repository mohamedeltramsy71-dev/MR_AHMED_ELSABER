using LmsPlatform.Domain.Entities;
using LmsPlatform.Domain.Enums;
using LmsPlatform.Infrastructure.Persistence;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.Data.SqlClient;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using System.Text.Json;
using Xunit;

namespace LmsPlatform.Tests.Integration;

[CollectionDefinition("api")]
public class ApiCollection : ICollectionFixture<ApiFixture> { }

/// يشغّل التطبيق كاملًا على داتابيز اختبار منفصلة تُبنى من جديد في كل تشغيل
public class ApiFixture : WebApplicationFactory<Program>, IAsyncLifetime
{
    public const string TeacherPassword = "Teacher#Test12345";

    private readonly string _connectionString;

    public string TeacherUserName { get; private set; } = "teacher";
    public string? TeacherToken { get; set; }

    /// مجلد ملفات دروس الـ PDF الخاصة (للتأكد من حذفها)
    public string LessonsFolder { get; } = Path.Combine(
        SolutionRoot() ?? throw new InvalidOperationException("LmsPlatform.sln not found"),
        "src", "LmsPlatform.API", "App_Data", "private", "lessons");

    public ApiFixture()
    {
        _connectionString = BuildTestConnectionString();

        // متغيرات البيئة تتفوّق على appsettings وuser-secrets ويقرؤها التطبيق قبل أي إعداد آخر
        Set("ConnectionStrings__Default", _connectionString);

        Set("Jwt__Issuer", "LmsPlatform");
        Set("Jwt__Audience", "LmsPlatformClients");
        Set("Jwt__Key", new string('t', 48));
        Set("Jwt__AccessTokenMinutes", "30");

        // لا إيميلات حقيقية في الاختبار (مسافة = غير مُعدّ، والمضيف وهمي كحماية إضافية)
        Set("Email__Host", "invalid.invalid");
        Set("Email__UserName", " ");
        Set("Email__Password", " ");

        // حدود الاختبار الواسعة كي لا يعطّلنا الـ Rate Limiting
        Set("RateLimiting__LoginPerMinute", "100000");
        Set("RateLimiting__JoinCodePerMinute", "100000");
        Set("RateLimiting__ChatMessagesPerMinute", "100000");
        Set("RateLimiting__TypingPerMinute", "100000");
        Set("RateLimiting__GeneralPerMinute", "1000000");
        Set("RateLimiting__AnonymousPerMinute", "1000000");

        Set("CourseCode__MaxFailedAttempts", "5");
        Set("CourseCode__LockMinutes", "10");
    }

    public async Task InitializeAsync()
    {
        await DropTestDatabaseAsync();

        // أول وصول لـ Services يشغّل التطبيق (Migrations + Seed في Program)
        using var scope = Services.CreateScope();
        var db = scope.ServiceProvider.GetRequiredService<AppDbContext>();

        // المدرس المزروع يبدأ بكلمة مرور مؤقتة: نثبّت كلمة مرور معروفة للاختبارات
        var teacher = await db.Users.FirstAsync(u => u.Role == UserRole.Teacher);
        teacher.PasswordHash = new PasswordHasher<User>().HashPassword(teacher, TeacherPassword);
        teacher.MustChangePassword = false;
        await db.SaveChangesAsync();

        TeacherUserName = teacher.UserName;
    }

    async Task IAsyncLifetime.DisposeAsync() => await base.DisposeAsync();

    // ---------- Helpers ----------

    private static void Set(string name, string value) => Environment.SetEnvironmentVariable(name, value);

    private static string BuildTestConnectionString()
    {
        var fromEnv = Environment.GetEnvironmentVariable("LMS_TEST_CONNECTION");
        var csb = new SqlConnectionStringBuilder(fromEnv ?? ReadDevelopmentConnectionString());

        if (fromEnv is null) csb.InitialCatalog = "LmsPlatformTestDb";

        // حماية: لا نمسح أبدًا داتابيز اسمها لا يدل على أنها للاختبار
        if (!csb.InitialCatalog.Contains("Test", StringComparison.OrdinalIgnoreCase))
            throw new InvalidOperationException(
                "The integration tests database name must contain 'Test' (set LMS_TEST_CONNECTION accordingly).");

        return csb.ConnectionString;
    }

    private static string ReadDevelopmentConnectionString()
    {
        var root = SolutionRoot();
        var file = root is null ? null : Path.Combine(root, "src", "LmsPlatform.API", "appsettings.Development.json");

        if (file is null || !File.Exists(file))
            throw new InvalidOperationException(
                "appsettings.Development.json was not found. Set the LMS_TEST_CONNECTION environment variable.");

        using var doc = JsonDocument.Parse(File.ReadAllText(file));
        return doc.RootElement.GetProperty("ConnectionStrings").GetProperty("Default").GetString()!;
    }

    private static string? SolutionRoot()
    {
        var dir = new DirectoryInfo(AppContext.BaseDirectory);
        while (dir is not null && !File.Exists(Path.Combine(dir.FullName, "LmsPlatform.sln")))
            dir = dir.Parent;

        return dir?.FullName;
    }

    private async Task DropTestDatabaseAsync()
    {
        var csb = new SqlConnectionStringBuilder(_connectionString);
        var name = csb.InitialCatalog;

        if (!name.Contains("Test", StringComparison.OrdinalIgnoreCase))
            throw new InvalidOperationException("Refusing to drop a database that is not a test database.");

        csb.InitialCatalog = "master";

        await using var conn = new SqlConnection(csb.ConnectionString);
        await conn.OpenAsync();

        await using var cmd = conn.CreateCommand();
        cmd.CommandText = """
            IF DB_ID(@name) IS NOT NULL
            BEGIN
                DECLARE @sql nvarchar(max) = N'ALTER DATABASE ' + QUOTENAME(@name)
                    + N' SET SINGLE_USER WITH ROLLBACK IMMEDIATE; DROP DATABASE ' + QUOTENAME(@name) + N';';
                EXEC sp_executesql @sql;
            END
            """;
        cmd.Parameters.AddWithValue("@name", name);
        await cmd.ExecuteNonQueryAsync();
    }
}