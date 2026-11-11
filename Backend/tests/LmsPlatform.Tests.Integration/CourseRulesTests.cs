using Xunit;

namespace LmsPlatform.Tests.Integration;

[Collection("api")]
public class CourseRulesTests
{
    private readonly TestApi _api;

    public CourseRulesTests(ApiFixture fx) => _api = new TestApi(fx);

    private async Task<List<int>> ExploreIdsAsync(TestStudent student, string title)
    {
        var url = $"/api/student/explore?search={Uri.EscapeDataString(title)}";
        var result = await TestApi.ExpectAsync(await _api.GetAsync(url, student.Token), 200);

        return result.Items().Select(i => i.Int("id")).ToList();
    }

    [Fact]
    public async Task Changing_a_students_level_keeps_enrolled_courses_and_switches_explore()
    {
        var levels = await _api.LevelIdsAsync();
        var oldCourse = await _api.CreatePublishedCourseAsync(levels[0]);
        var newCourse = await _api.CreatePublishedCourseAsync(levels[1]);
        var student = await _api.CreateStudentAsync(levels[0]);
        var teacher = await _api.TeacherTokenAsync();

        await _api.EnrollAsync(student, oldCourse);

        await TestApi.SuccessAsync(await _api.PatchAsync($"/api/students/{student.Id}/level",
            new { levelId = levels[1] }, teacher));

        // الكورس القديم يبقى متاحًا لأنه مسجَّل فيه
        var mine = await _api.GetAsync("/api/student/my-courses", student.Token);
        Assert.Contains(oldCourse.Title, await mine.Content.ReadAsStringAsync());
        await TestApi.ExpectAsync(await _api.GetAsync($"/api/student/courses/{oldCourse.Id}", student.Token), 200);

        // Explore يعرض كورسات المستوى الجديد فقط
        Assert.Contains(newCourse.Id, await ExploreIdsAsync(student, newCourse.Title));
        Assert.DoesNotContain(oldCourse.Id, await ExploreIdsAsync(student, oldCourse.Title));
    }

    [Fact]
    public async Task Deleting_a_lesson_recalculates_students_progress()
    {
        var level = (await _api.LevelIdsAsync())[0];
        var course = await _api.CreatePublishedCourseAsync(level);
        var student = await _api.CreateStudentAsync(level);
        var teacher = await _api.TeacherTokenAsync();

        var second = await TestApi.SuccessAsync(await _api.PostAsync($"/api/sections/{course.SectionId}/lessons",
            new { title = "درس ثاني", lessonType = "Text", textContent = "<p>2</p>" }, teacher));

        await _api.EnrollAsync(student, course);

        var done = await _api.CompleteLessonAsync(student, course.LessonId);
        Assert.Equal(50, done.Num("progressPercent"));

        await TestApi.SuccessAsync(await _api.DeleteAsync($"/api/lessons/{second.Int("id")}", teacher));

        var learn = await TestApi.ExpectAsync(await _api.GetAsync($"/api/student/courses/{course.Id}/learn", student.Token), 200);
        Assert.Equal(100, learn.Num("progressPercent"));
    }
}