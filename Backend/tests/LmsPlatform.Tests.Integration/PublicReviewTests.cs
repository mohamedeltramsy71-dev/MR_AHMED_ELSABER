using System.Text.Json;
using Xunit;

namespace LmsPlatform.Tests.Integration;

[Collection("api")]
public class PublicReviewTests
{
    private readonly TestApi _api;

    public PublicReviewTests(ApiFixture fx) => _api = new TestApi(fx);

    private async Task ReviewAsync(TestStudent student, TestCourse course, object body)
    {
        await _api.FinishCourseAsync(student, course);
        await TestApi.ExpectAsync(
            await _api.PostAsync($"/api/student/courses/{course.Id}/review", body, student.Token), 201);
    }

    [Fact]
    public async Task Visitors_see_all_commented_reviews_with_names_and_the_total_average_without_logging_in()
    {
        var level = (await _api.LevelIdsAsync())[0];
        var course = await _api.CreatePublishedCourseAsync(level);

        var named = await _api.CreateStudentAsync(level);
        var anonymous = await _api.CreateStudentAsync(level);
        var silent = await _api.CreateStudentAsync(level);

        // سلبي بتعليق، مجهول بتعليق، وبدون تعليق
        await ReviewAsync(named, course, new { rating = 2, improveText = "الصوت ضعيف", isAnonymous = false });
        await ReviewAsync(anonymous, course, new { rating = 5, likedText = "رائع", isAnonymous = true });
        await ReviewAsync(silent, course, new { rating = 4, isAnonymous = false });

        // بدون أي توكن
        var response = await _api.GetAsync($"/api/public/reviews?courseId={course.Id}");
        var text = await response.Content.ReadAsStringAsync();
        var list = await TestApi.ExpectAsync(response, 200);

        var items = list.Items().ToList();
        Assert.Equal(2, items.Count); // التقييم بدون تعليق لا يظهر في القائمة

        var negative = items.Single(i => i.Int("rating") == 2);
        Assert.Equal(named.FullName, negative.Str("reviewerName"));
        Assert.Equal("الصوت ضعيف", negative.Str("improveText"));

        var hidden = items.Single(i => i.Int("rating") == 5);
        Assert.Equal("طالب", hidden.Str("reviewerName"));

        // المجهول: لا اسم ولا معرّف في أي مكان من الرد
        Assert.DoesNotContain(anonymous.FullName, text);
        Assert.DoesNotContain(anonymous.UserName, text);
        Assert.DoesNotContain("studentId", text, StringComparison.OrdinalIgnoreCase);

        // الملخص: المتوسط على الكل (2 + 5 + 4) / 3
        var summary = await TestApi.ExpectAsync(await _api.GetAsync($"/api/public/reviews/summary?courseId={course.Id}"), 200);
        Assert.Equal(3, summary.Int("count"));
        Assert.Equal(2, summary.Int("commentsCount"));
        Assert.Equal(3.7, summary.Num("averageRating"), 1);
        Assert.Equal(1, summary.GetProperty("distribution").Int("2"));
        Assert.Equal(1, summary.GetProperty("distribution").Int("4"));
        Assert.Equal(1, summary.GetProperty("distribution").Int("5"));
    }

    [Fact]
    public async Task Public_list_is_paged_and_filterable_by_rating()
    {
        var level = (await _api.LevelIdsAsync())[0];
        var course = await _api.CreatePublishedCourseAsync(level);

        await ReviewAsync(await _api.CreateStudentAsync(level), course, new { rating = 1, likedText = "أ", isAnonymous = false });
        await ReviewAsync(await _api.CreateStudentAsync(level), course, new { rating = 5, likedText = "ب", isAnonymous = false });

        var page = await TestApi.ExpectAsync(await _api.GetAsync($"/api/public/reviews?courseId={course.Id}&pageSize=1"), 200);
        Assert.Equal(2, page.Int("total"));
        Assert.Single(page.Items());

        var onlyFive = await TestApi.ExpectAsync(await _api.GetAsync($"/api/public/reviews?courseId={course.Id}&rating=5"), 200);
        Assert.Equal("ب", onlyFive.Items().Single().Str("likedText"));
    }

    [Fact]
    public async Task Summary_of_a_course_without_reviews_is_empty_not_an_error()
    {
        var level = (await _api.LevelIdsAsync())[0];
        var course = await _api.CreatePublishedCourseAsync(level);

        var summary = await TestApi.ExpectAsync(await _api.GetAsync($"/api/public/reviews/summary?courseId={course.Id}"), 200);

        Assert.Equal(0, summary.Int("count"));
        Assert.Equal(JsonValueKind.Null, summary.GetProperty("averageRating").ValueKind);
    }
}