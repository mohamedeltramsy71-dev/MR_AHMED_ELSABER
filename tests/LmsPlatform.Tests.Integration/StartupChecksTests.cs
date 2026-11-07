using LmsPlatform.API.Extensions;
using Microsoft.Extensions.Configuration;
using Xunit;

namespace LmsPlatform.Tests.Integration;

public class StartupChecksTests
{
    private static StartupCheckResult Run(Action<Dictionary<string, string?>>? tweak = null)
    {
        var values = new Dictionary<string, string?>
        {
            ["Jwt:Key"] = new string('k', 48),
            ["ConnectionStrings:Default"] = "Server=db.host;Database=Lms;User Id=u;Password=Str0ngP4ss;TrustServerCertificate=True",
            ["App:PublicBaseUrl"] = "https://lms.mysite.com",
            ["Seed:TeacherPassword"] = "T3mp#Strong99",
            ["Seed:TeacherEmail"] = "owner@mysite.com",
            ["Email:UserName"] = "me@gmail.com",
            ["Email:Password"] = "abcdabcdabcdabcd"
        };
        tweak?.Invoke(values);

        return StartupChecks.Validate(new ConfigurationBuilder().AddInMemoryCollection(values).Build());
    }

    [Fact]
    public void GoodConfig_HasNoErrorsOrWarnings()
    {
        var r = Run();

        Assert.Empty(r.Errors);
        Assert.Empty(r.Warnings);
    }

    [Fact]
    public void ShortJwtKey_IsAnError()
        => Assert.Contains(Run(v => v["Jwt:Key"] = "short").Errors, e => e.Contains("Jwt:Key"));

    [Fact]
    public void DevJwtKey_IsAnError()
        => Assert.Contains(Run(v => v["Jwt:Key"] = "dev-only-change-me-0123456789-abcdefghijklmnop").Errors,
            e => e.Contains("Jwt:Key"));

    [Fact]
    public void PlaceholderJwtKey_IsAnError()
        => Assert.Contains(Run(v => v["Jwt:Key"] = "<random-secret-48-bytes-base64-xxxxxxxxxxxx>").Errors,
            e => e.Contains("Jwt:Key"));

    [Fact]
    public void MissingConnectionString_IsAnError()
        => Assert.Contains(Run(v => v.Remove("ConnectionStrings:Default")).Errors, e => e.Contains("ConnectionStrings"));

    [Fact]
    public void PlaceholderConnectionString_IsAnError()
        => Assert.Contains(Run(v => v["ConnectionStrings:Default"] = "Server=<host>;Database=<db>").Errors,
            e => e.Contains("ConnectionStrings"));

    [Theory]
    [InlineData("http://lms.mysite.com")]       // ليس https
    [InlineData("lms.mysite.com")]              // ليس رابطًا مطلقًا
    [InlineData("https://localhost:5001")]
    [InlineData("https://example.com")]
    [InlineData("")]
    public void BadPublicBaseUrl_IsAnError(string url)
        => Assert.Contains(Run(v => v["App:PublicBaseUrl"] = url).Errors, e => e.Contains("PublicBaseUrl"));

    [Theory]
    [InlineData("Teacher#1234")]                // كلمة مرور التطوير
    [InlineData("<strong temporary password>")]
    [InlineData("")]
    public void WeakOrDefaultSeedPassword_IsAnError(string password)
        => Assert.Contains(Run(v => v["Seed:TeacherPassword"] = password).Errors, e => e.Contains("Seed:TeacherPassword"));

    [Fact]
    public void MissingEmailSettings_IsOnlyAWarning()
    {
        var r = Run(v => { v.Remove("Email:UserName"); v.Remove("Email:Password"); });

        Assert.Empty(r.Errors);
        Assert.Contains(r.Warnings, w => w.Contains("Email"));
    }

    [Fact]
    public void PlaceholderSeedEmail_IsOnlyAWarning()
    {
        var r = Run(v => v["Seed:TeacherEmail"] = "teacher@example.com");

        Assert.Empty(r.Errors);
        Assert.Contains(r.Warnings, w => w.Contains("Seed:TeacherEmail"));
    }

    [Fact]
    public void AllProblems_AreReportedTogether()
    {
        var r = Run(v =>
        {
            v["Jwt:Key"] = "short";
            v["App:PublicBaseUrl"] = "http://localhost";
            v.Remove("ConnectionStrings:Default");
        });

        Assert.True(r.Errors.Count >= 3);
    }

    [Fact]
    public void ErrorMessages_NeverContainSecretValues()
    {
        const string secret = "SuperSecretValue123";
        var r = Run(v =>
        {
            v["Jwt:Key"] = "dev-only-" + secret;
            v["Seed:TeacherPassword"] = "Teacher#1234";
        });

        Assert.DoesNotContain(r.Errors.Concat(r.Warnings), m => m.Contains(secret) || m.Contains("Teacher#1234"));
    }
}