using System.Net.Http.Headers;
using System.Net.Http.Json;
using System.Text.Json;
using System.Text.Json.Serialization;
using Microsoft.AspNetCore.Mvc.Testing;
using Xunit;

namespace LmsPlatform.Tests.Integration;

public record TestStudent(int Id, string FullName, string UserName, string Password, string Token);

public record TestCourse(int Id, string Title, string AccessCode, int SectionId, int LessonId);

public static class JsonExt
{
    public static int Int(this JsonElement e, string name) => e.GetProperty(name).GetInt32();
    public static string Str(this JsonElement e, string name) => e.GetProperty(name).GetString()!;
    public static bool Bool(this JsonElement e, string name) => e.GetProperty(name).GetBoolean();
    public static double Num(this JsonElement e, string name) => e.GetProperty(name).GetDouble();

    /// مصفوفة مباشرة أو كائن فيه items (PagedResult)
    public static IEnumerable<JsonElement> Items(this JsonElement e)
        => e.ValueKind == JsonValueKind.Array ? e.EnumerateArray() : e.GetProperty("items").EnumerateArray();
}

public sealed class TestApi
{
    public const string StudentFirstPassword = "Temp#1234ab";
    public const string StudentFinalPassword = "Final#5678cd";

    private static readonly JsonSerializerOptions Json = new(JsonSerializerDefaults.Web)
    {
        Converters = { new JsonStringEnumConverter() }
    };

    private readonly ApiFixture _fx;

    public HttpClient Http { get; }

    public TestApi(ApiFixture fx)
    {
        _fx = fx;
        Http = fx.CreateClient(new WebApplicationFactoryClientOptions
        {
            AllowAutoRedirect = false,
            BaseAddress = new Uri("http://localhost")
        });
    }

    // ---------- HTTP ----------

    public Task<HttpResponseMessage> SendAsync(HttpMethod method, string url, string? token = null, object? body = null)
    {
        var request = new HttpRequestMessage(method, url);

        if (token is not null)
            request.Headers.Authorization = new AuthenticationHeaderValue("Bearer", token);

        if (body is not null)
            request.Content = JsonContent.Create(body, body.GetType(), null, Json);

        return Http.SendAsync(request);
    }

    public Task<HttpResponseMessage> GetAsync(string url, string? token = null) => SendAsync(HttpMethod.Get, url, token);
    public Task<HttpResponseMessage> PostAsync(string url, object? body = null, string? token = null) => SendAsync(HttpMethod.Post, url, token, body);
    public Task<HttpResponseMessage> PutAsync(string url, object? body, string? token = null) => SendAsync(HttpMethod.Put, url, token, body);
    public Task<HttpResponseMessage> PatchAsync(string url, object? body = null, string? token = null) => SendAsync(HttpMethod.Patch, url, token, body);
    public Task<HttpResponseMessage> DeleteAsync(string url, string? token = null) => SendAsync(HttpMethod.Delete, url, token);

    // ---------- Assertions ----------

    /// يتحقق من الحالة (وكود الخطأ لو طُلب) ويرجّع الـ JSON
    public static async Task<JsonElement> ExpectAsync(HttpResponseMessage r, int status, string? code = null)
    {
        var text = await r.Content.ReadAsStringAsync();
        var where = $"{r.RequestMessage?.Method} {r.RequestMessage?.RequestUri?.PathAndQuery}";

        Assert.True((int)r.StatusCode == status, $"{where} -> expected {status} but got {(int)r.StatusCode}: {text}");

        var root = Parse(r, text);

        if (code is not null)
            Assert.True(
                root.ValueKind == JsonValueKind.Object && root.TryGetProperty("code", out var c) && c.GetString() == code,
                $"{where} -> expected code {code} but body was: {text}");

        return root;
    }

    /// أي نجاح (2xx)
    public static async Task<JsonElement> SuccessAsync(HttpResponseMessage r)
    {
        var text = await r.Content.ReadAsStringAsync();
        var where = $"{r.RequestMessage?.Method} {r.RequestMessage?.RequestUri?.PathAndQuery}";

        Assert.True(r.IsSuccessStatusCode, $"{where} -> HTTP {(int)r.StatusCode}: {text}");
        return Parse(r, text);
    }

    private static JsonElement Parse(HttpResponseMessage r, string text)
    {
        var isJson = r.Content.Headers.ContentType?.MediaType?.Contains("json", StringComparison.OrdinalIgnoreCase) == true;
        return !string.IsNullOrWhiteSpace(text) && isJson ? JsonDocument.Parse(text).RootElement.Clone() : default;
    }

    // ---------- بيانات الاختبار ----------

    public async Task<string> TeacherTokenAsync()
    {
        if (_fx.TeacherToken is not null) return _fx.TeacherToken;

        var login = await ExpectAsync(
            await PostAsync("/api/auth/login", new { userName = _fx.TeacherUserName, password = ApiFixture.TeacherPassword }), 200);

        _fx.TeacherToken = login.Str("accessToken");
        return _fx.TeacherToken;
    }

    /// أول 3 مستويات مزروعة في داتابيز الاختبار
    public async Task<int[]> LevelIdsAsync()
    {
        var teacher = await TeacherTokenAsync();
        var levels = await SuccessAsync(await GetAsync("/api/levels", teacher));

        return levels.Items().Select(l => l.Int("id")).OrderBy(i => i).Take(3).ToArray();
    }

    /// طالب جديد بمستوى معيّن. activate = يغيّر كلمة المرور المؤقتة فيصبح جاهزًا للاستخدام
    public async Task<TestStudent> CreateStudentAsync(int levelId, bool activate = true)
    {
        var teacher = await TeacherTokenAsync();

        var userName = "st" + Guid.NewGuid().ToString("N")[..10];
        var fullName = "طالب " + userName;

        await SuccessAsync(await PostAsync("/api/students", new
        {
            fullName,
            userName,
            email = userName + "@test.local",
            password = StudentFirstPassword,
            levelId,
            sendWelcomeEmail = false
        }, teacher));

        var login = await ExpectAsync(
            await PostAsync("/api/auth/login", new { userName, password = StudentFirstPassword }), 200);

        var id = login.GetProperty("user").Int("id");
        var token = login.Str("accessToken");
        var password = StudentFirstPassword;

        if (activate)
        {
            var changed = await ExpectAsync(await PostAsync("/api/auth/change-password", new
            {
                currentPassword = StudentFirstPassword,
                newPassword = StudentFinalPassword
            }, token), 200);

            token = changed.Str("accessToken");
            password = StudentFinalPassword;
        }

        return new TestStudent(id, fullName, userName, password, token);
    }

    /// كورس منشور فيه قسم ودرس نصي
    public async Task<TestCourse> CreatePublishedCourseAsync(int levelId, bool reviewRequired = false)
    {
        var teacher = await TeacherTokenAsync();
        var title = "كورس " + Guid.NewGuid().ToString("N")[..8];

        var created = await SuccessAsync(await PostAsync("/api/courses", new
        {
            title,
            levelId,
            shortDescription = "وصف قصير",
            description = "وصف كامل للكورس",
            certificateEnabled = true,
            reviewRequiredForCertificate = reviewRequired
        }, teacher));
        var courseId = created.Int("id");

        if (reviewRequired)
            await SuccessAsync(await PatchAsync($"/api/courses/{courseId}/settings",
                new { certificateEnabled = true, reviewRequiredForCertificate = true }, teacher));

        var details = await SuccessAsync(await GetAsync($"/api/courses/{courseId}", teacher));
        Assert.True(details.Bool("reviewRequiredForCertificate") == reviewRequired,
            "reviewRequiredForCertificate was not applied to the course");

        var section = await SuccessAsync(await PostAsync($"/api/courses/{courseId}/sections", new { title = "قسم" }, teacher));
        var lesson = await SuccessAsync(await PostAsync($"/api/sections/{section.Int("id")}/lessons", new
        {
            title = "درس",
            lessonType = "Text",
            textContent = "<p>محتوى الدرس</p>"
        }, teacher));

        await SuccessAsync(await PatchAsync($"/api/courses/{courseId}/publish", null, teacher));

        return new TestCourse(courseId, title, details.Str("accessCode"), section.Int("id"), lesson.Int("id"));
    }

    public async Task<JsonElement> EnrollAsync(TestStudent student, TestCourse course)
        => await ExpectAsync(await PostAsync($"/api/student/courses/{course.Id}/enroll",
            new { accessCode = course.AccessCode }, student.Token), 200);

    public async Task<JsonElement> CompleteLessonAsync(TestStudent student, int lessonId)
        => await ExpectAsync(await PostAsync($"/api/student/lessons/{lessonId}/complete", null, student.Token), 200);

    /// ينضم الطالب ويكمل الدرس الوحيد: ينتهي الكورس وتصدر الشهادة
    public async Task FinishCourseAsync(TestStudent student, TestCourse course)
    {
        await EnrollAsync(student, course);
        var result = await CompleteLessonAsync(student, course.LessonId);
        Assert.True(result.Bool("courseCompleted"), "the course should be completed after its only lesson");
    }
}