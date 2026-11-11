using System.Text.Json;
using Xunit;

namespace LmsPlatform.Tests.Integration;

[Collection("api")]
public class ReviewFlowTests
{
    private readonly TestApi _api;

    public ReviewFlowTests(ApiFixture fx) => _api = new TestApi(fx);

    private async Task<JsonElement> CertificateOfAsync(TestStudent student, TestCourse course)
    {
        var all = await TestApi.ExpectAsync(await _api.GetAsync("/api/student/certificates", student.Token), 200);
        return all.Items().Single(c => c.Int("courseId") == course.Id);
    }

    [Fact]
    public async Task Claiming_requires_a_review_when_the_course_demands_it_and_anonymous_reviews_hide_the_name()
    {
        var level = (await _api.LevelIdsAsync())[0];
        var course = await _api.CreatePublishedCourseAsync(level, reviewRequired: true);
        var student = await _api.CreateStudentAsync(level);
        var teacher = await _api.TeacherTokenAsync();

        await _api.FinishCourseAsync(student, course);

        var cert = await CertificateOfAsync(student, course);
        Assert.True(cert.Bool("needsReview"));
        Assert.False(cert.Bool("canClaim"));

        await TestApi.ExpectAsync(await _api.PostAsync($"/api/student/certificates/{cert.Int("id")}/claim", null, student.Token),
            409, "REVIEW_REQUIRED");

        var url = $"/api/student/courses/{course.Id}/review";
        var body = new { rating = 5, likedText = "ممتاز", wouldRecommend = true, isAnonymous = true };

        await TestApi.ExpectAsync(await _api.PostAsync(url, body, student.Token), 201);
        await TestApi.ExpectAsync(await _api.PostAsync(url, body, student.Token), 409, "REVIEW_ALREADY_EXISTS");

        await TestApi.ExpectAsync(await _api.PostAsync($"/api/student/certificates/{cert.Int("id")}/claim", null, student.Token), 200);

        // المدرس: التقييم ظاهر بدون أي اسم أو معرّف
        var response = await _api.GetAsync($"/api/teacher/reviews?courseId={course.Id}", teacher);
        var text = await response.Content.ReadAsStringAsync();
        var reviews = await TestApi.ExpectAsync(response, 200);

        var review = reviews.Items().Single();
        Assert.Equal(5, review.Int("rating"));
        Assert.Equal(JsonValueKind.Null, review.GetProperty("student").ValueKind);
        Assert.DoesNotContain(student.FullName, text);
        Assert.DoesNotContain(student.UserName, text);

        var summary = await TestApi.ExpectAsync(await _api.GetAsync($"/api/teacher/reviews/summary?courseId={course.Id}", teacher), 200);
        Assert.Equal(1, summary.Int("count"));
        Assert.Equal(5, summary.Num("averageRating"));
    }

    [Fact]
    public async Task Review_is_not_allowed_before_finishing_the_course()
    {
        var level = (await _api.LevelIdsAsync())[0];
        var course = await _api.CreatePublishedCourseAsync(level, reviewRequired: true);
        var student = await _api.CreateStudentAsync(level);

        await _api.EnrollAsync(student, course);

        await TestApi.ExpectAsync(await _api.PostAsync($"/api/student/courses/{course.Id}/review",
            new { rating = 4, isAnonymous = false }, student.Token), 409, "REVIEW_NOT_ALLOWED");
    }

    [Fact]
    public async Task Named_review_shows_the_student_to_the_teacher()
    {
        var level = (await _api.LevelIdsAsync())[0];
        var course = await _api.CreatePublishedCourseAsync(level);
        var student = await _api.CreateStudentAsync(level);
        var teacher = await _api.TeacherTokenAsync();

        await _api.FinishCourseAsync(student, course);

        await TestApi.ExpectAsync(await _api.PostAsync($"/api/student/courses/{course.Id}/review",
            new { rating = 3, isAnonymous = false }, student.Token), 201);

        var reviews = await TestApi.ExpectAsync(await _api.GetAsync($"/api/teacher/reviews?courseId={course.Id}", teacher), 200);

        var review = reviews.Items().Single();
        Assert.Equal(student.FullName, review.GetProperty("student").Str("fullName"));
    }
}