using System.Text.Json;
using Xunit;

namespace LmsPlatform.Tests.Integration;

[Collection("api")]
public class LevelAccessTests
{
    private readonly TestApi _api;

    public LevelAccessTests(ApiFixture fx) => _api = new TestApi(fx);

    private async Task<List<int>> ExploreIdsAsync(TestStudent student, TestCourse course)
    {
        var url = $"/api/student/explore?search={Uri.EscapeDataString(course.Title)}";
        var result = await TestApi.ExpectAsync(await _api.GetAsync(url, student.Token), 200);

        return result.Items().Select(i => i.Int("id")).ToList();
    }

    [Fact]
    public async Task Student_sees_only_published_courses_of_their_own_level()
    {
        var levels = await _api.LevelIdsAsync();
        var course = await _api.CreatePublishedCourseAsync(levels[0]);
        var sameLevel = await _api.CreateStudentAsync(levels[0]);
        var otherLevel = await _api.CreateStudentAsync(levels[1]);

        Assert.Contains(course.Id, await ExploreIdsAsync(sameLevel, course));
        Assert.DoesNotContain(course.Id, await ExploreIdsAsync(otherLevel, course));
    }

    [Fact]
    public async Task Other_level_gets_LEVEL_MISMATCH_on_details_enroll_and_join()
    {
        var levels = await _api.LevelIdsAsync();
        var course = await _api.CreatePublishedCourseAsync(levels[0]);
        var outsider = await _api.CreateStudentAsync(levels[1]);

        await TestApi.ExpectAsync(await _api.GetAsync($"/api/student/courses/{course.Id}", outsider.Token), 403, "LEVEL_MISMATCH");

        await TestApi.ExpectAsync(await _api.PostAsync($"/api/student/courses/{course.Id}/enroll",
            new { accessCode = course.AccessCode }, outsider.Token), 403, "LEVEL_MISMATCH");

        await TestApi.ExpectAsync(await _api.PostAsync("/api/student/courses/join",
            new { accessCode = course.AccessCode }, outsider.Token), 403, "LEVEL_MISMATCH");
    }

    [Fact]
    public async Task Course_details_and_explore_never_leak_the_access_code()
    {
        var levels = await _api.LevelIdsAsync();
        var course = await _api.CreatePublishedCourseAsync(levels[0]);
        var student = await _api.CreateStudentAsync(levels[0]);

        var details = await _api.GetAsync($"/api/student/courses/{course.Id}", student.Token);
        var detailsText = await details.Content.ReadAsStringAsync();
        Assert.Equal(200, (int)details.StatusCode);
        Assert.DoesNotContain("accessCode", detailsText, StringComparison.OrdinalIgnoreCase);
        Assert.DoesNotContain(course.AccessCode, detailsText, StringComparison.OrdinalIgnoreCase);

        var explore = await _api.GetAsync($"/api/student/explore?search={Uri.EscapeDataString(course.Title)}", student.Token);
        var exploreText = await explore.Content.ReadAsStringAsync();
        Assert.DoesNotContain("accessCode", exploreText, StringComparison.OrdinalIgnoreCase);
    }

    [Fact]
    public async Task Unpublished_course_disappears_for_students()
    {
        var levels = await _api.LevelIdsAsync();
        var course = await _api.CreatePublishedCourseAsync(levels[0]);
        var student = await _api.CreateStudentAsync(levels[0]);
        var teacher = await _api.TeacherTokenAsync();

        Assert.Contains(course.Id, await ExploreIdsAsync(student, course));

        await TestApi.SuccessAsync(await _api.PatchAsync($"/api/courses/{course.Id}/unpublish", null, teacher));

        Assert.DoesNotContain(course.Id, await ExploreIdsAsync(student, course));
        await TestApi.ExpectAsync(await _api.GetAsync($"/api/student/courses/{course.Id}", student.Token), 404);
    }
}