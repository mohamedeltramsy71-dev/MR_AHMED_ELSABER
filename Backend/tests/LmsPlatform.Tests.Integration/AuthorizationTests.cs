using Xunit;

namespace LmsPlatform.Tests.Integration;

[Collection("api")]
public class AuthorizationTests
{
    private readonly TestApi _api;

    public AuthorizationTests(ApiFixture fx) => _api = new TestApi(fx);

    [Theory]
    [InlineData("/api/students")]
    [InlineData("/api/courses")]
    [InlineData("/api/levels")]
    [InlineData("/api/student/explore")]
    [InlineData("/api/student/home")]
    [InlineData("/api/teacher/dashboard")]
    [InlineData("/api/notifications")]
    [InlineData("/api/profile")]
    [InlineData("/api/chat/unread-count")]
    public async Task Protected_endpoints_require_a_token(string url)
        => Assert.Equal(401, (int)(await _api.GetAsync(url)).StatusCode);

    [Fact]
    public async Task Public_endpoints_need_no_token()
    {
        var health = await TestApi.ExpectAsync(await _api.GetAsync("/health"), 200);
        Assert.Equal("Healthy", health.Str("status"));

        // رقم شهادة غير موجود: 404 (وليس 401)
        await TestApi.ExpectAsync(await _api.GetAsync("/api/certificates/verify/LMS-2026-ABCDEF"), 404);
    }

    [Fact]
    public async Task Unknown_user_and_wrong_password_get_the_same_answer()
    {
        var unknown = await TestApi.ExpectAsync(await _api.PostAsync("/api/auth/login",
            new { userName = "nobody" + Guid.NewGuid().ToString("N")[..8], password = "Whatever#123" }), 401);

        var wrongPassword = await TestApi.ExpectAsync(await _api.PostAsync("/api/auth/login",
            new { userName = "teacher", password = "Wrong#Password1" }), 401);

        // لا يُكشف هل اسم المستخدم موجود
        Assert.Equal(unknown.Str("title"), wrongPassword.Str("title"));
    }

    [Fact]
    public async Task Students_cannot_use_teacher_endpoints()
    {
        var levels = await _api.LevelIdsAsync();
        var student = await _api.CreateStudentAsync(levels[0]);

        string[] teacherUrls =
        {
            "/api/students", "/api/courses", "/api/teacher/dashboard",
            "/api/teacher/reviews", "/api/teacher/notes", "/api/teacher/certificates", "/api/chat/conversations"
        };

        var failures = new List<string>();
        foreach (var url in teacherUrls)
        {
            var status = (int)(await _api.GetAsync(url, student.Token)).StatusCode;
            if (status != 403) failures.Add($"{url} -> {status}");
        }

        // GET /api/levels مفتوح لأي مستخدم مسجّل (الطالب محتاجه)، لكن الكتابة للمدرس فقط
        var create = await _api.PostAsync("/api/levels", new { name = "Student-Should-Not-Create" }, student.Token);
        if ((int)create.StatusCode != 403) failures.Add($"POST /api/levels -> {(int)create.StatusCode}");

        Assert.True(failures.Count == 0, "Expected 403: " + string.Join(", ", failures));
    }

    [Fact]
    public async Task Teacher_cannot_use_student_endpoints()
    {
        var teacher = await _api.TeacherTokenAsync();

        string[] studentUrls =
        {
            "/api/student/explore", "/api/student/home", "/api/student/my-courses",
            "/api/student/certificates", "/api/student/notes", "/api/chat/conversation"
        };

        var failures = new List<string>();
        foreach (var url in studentUrls)
        {
            var status = (int)(await _api.GetAsync(url, teacher)).StatusCode;
            if (status != 403) failures.Add($"{url} -> {status}");
        }

        Assert.True(failures.Count == 0, "Expected 403: " + string.Join(", ", failures));
    }

    [Fact]
    public async Task Student_who_must_change_password_is_blocked_until_the_password_is_changed()
    {
        var levels = await _api.LevelIdsAsync();
        var student = await _api.CreateStudentAsync(levels[0], activate: false);

        // محجوب على الـ API والـ Hub
        await TestApi.ExpectAsync(await _api.GetAsync("/api/student/explore", student.Token), 403, "PASSWORD_CHANGE_REQUIRED");
        await TestApi.ExpectAsync(await _api.PostAsync("/hubs/app/negotiate?negotiateVersion=1", null, student.Token), 403, "PASSWORD_CHANGE_REQUIRED");

        // المسموح: me وتغيير كلمة المرور
        var me = await TestApi.ExpectAsync(await _api.GetAsync("/api/auth/me", student.Token), 200);
        Assert.True(me.Bool("mustChangePassword"));

        var changed = await TestApi.ExpectAsync(await _api.PostAsync("/api/auth/change-password",
            new { currentPassword = TestApi.StudentFirstPassword, newPassword = TestApi.StudentFinalPassword },
            student.Token), 200);

        // التوكن الجديد بدون القيد
        var token = changed.Str("accessToken");
        await TestApi.ExpectAsync(await _api.GetAsync("/api/student/explore", token), 200);
        await TestApi.ExpectAsync(await _api.PostAsync("/hubs/app/negotiate?negotiateVersion=1", null, token), 200);
    }

    [Fact]
    public async Task Hub_requires_a_token()
        => Assert.Equal(401, (int)(await _api.PostAsync("/hubs/app/negotiate?negotiateVersion=1")).StatusCode);

    [Fact]
    public async Task Login_accepts_username_in_any_case_and_email()
    {
        var levels = await _api.LevelIdsAsync();
        var student = await _api.CreateStudentAsync(levels[0]);

        await TestApi.ExpectAsync(await _api.PostAsync("/api/auth/login",
            new { userName = student.UserName.ToUpperInvariant(), password = student.Password }), 200);

        await TestApi.ExpectAsync(await _api.PostAsync("/api/auth/login",
            new { userName = student.UserName + "@test.local", password = student.Password }), 200);
    }
}