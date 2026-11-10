using System.Text.Json;
using Xunit;

namespace LmsPlatform.Tests.Integration;

[Collection("api")]
public class ContractShapeTests
{
    private readonly TestApi _api;

    public ContractShapeTests(ApiFixture fx) => _api = new TestApi(fx);

    [Fact]
    public async Task Course_students_list_has_null_certificate_status_until_a_certificate_exists()
    {
        var level = (await _api.LevelIdsAsync())[0];
        var course = await _api.CreatePublishedCourseAsync(level);
        var student = await _api.CreateStudentAsync(level);
        var teacher = await _api.TeacherTokenAsync();

        await _api.EnrollAsync(student, course);

        var before = await TestApi.ExpectAsync(await _api.GetAsync($"/api/courses/{course.Id}/students", teacher), 200);
        var row = before.Items().Single();

        Assert.Equal(JsonValueKind.Null, row.GetProperty("certificateStatus").ValueKind);
        Assert.Equal(JsonValueKind.Null, row.GetProperty("completedAt").ValueKind);

        await _api.FinishCourseAsync(student, course);

        var after = await TestApi.ExpectAsync(await _api.GetAsync($"/api/courses/{course.Id}/students", teacher), 200);
        var done = after.Items().Single();

        Assert.Equal("Available", done.Str("certificateStatus"));
        Assert.Equal(JsonValueKind.String, done.GetProperty("completedAt").ValueKind);
    }

    [Fact]
    public async Task Untyped_endpoints_return_the_shapes_the_frontend_guide_documents()
    {
        var level = (await _api.LevelIdsAsync())[0];
        var student = await _api.CreateStudentAsync(level);
        var teacher = await _api.TeacherTokenAsync();

        var notifications = await TestApi.ExpectAsync(await _api.GetAsync("/api/notifications/unread-count", student.Token), 200);
        Assert.True(notifications.TryGetProperty("count", out _));

        var chat = await TestApi.ExpectAsync(await _api.GetAsync("/api/chat/unread-count", student.Token), 200);
        Assert.True(chat.TryGetProperty("count", out _));

        var seen = await TestApi.ExpectAsync(await _api.PostAsync("/api/teacher/reviews/seen-all", null, teacher), 200);
        Assert.True(seen.TryGetProperty("marked", out _));
    }
}