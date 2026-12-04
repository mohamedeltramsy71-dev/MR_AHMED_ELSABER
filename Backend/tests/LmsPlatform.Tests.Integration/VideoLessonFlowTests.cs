using System.Text.Json;
using Xunit;

namespace LmsPlatform.Tests.Integration;

[Collection("api")]
public class VideoLessonFlowTests
{
    private const string YouTubeUrl = "https://www.youtube.com/watch?v=dQw4w9WgXcQ";
    private const string ExpectedEmbed = "https://www.youtube-nocookie.com/embed/dQw4w9WgXcQ";

    private readonly TestApi _api;

    public VideoLessonFlowTests(ApiFixture fx) => _api = new TestApi(fx);

    private static string LearnUrl(int courseId) => $"/api/student/courses/{courseId}/learn";

    private static JsonElement FindLesson(JsonElement root, int lessonId)
        => root.GetProperty("sections").EnumerateArray()
            .SelectMany(s => s.GetProperty("lessons").EnumerateArray())
            .Single(l => l.Int("id") == lessonId);

    private static void AssertYouTube(JsonElement lesson)
    {
        Assert.Equal("youtube", lesson.Str("videoProvider"));
        Assert.Equal("dQw4w9WgXcQ", lesson.Str("videoId"));
        Assert.Equal(ExpectedEmbed, lesson.Str("embedUrl"));
        Assert.Equal(YouTubeUrl, lesson.Str("contentUrl"));
    }

    [Fact]
    public async Task Video_lesson_exposes_embed_data_to_teacher_and_student()
    {
        var level = (await _api.LevelIdsAsync())[0];
        var course = await _api.CreatePublishedCourseAsync(level);
        var student = await _api.CreateStudentAsync(level);
        var teacher = await _api.TeacherTokenAsync();

        var created = await TestApi.SuccessAsync(await _api.PostAsync($"/api/sections/{course.SectionId}/lessons", new
        {
            title = "فيديو",
            lessonType = "Video",
            contentUrl = YouTubeUrl
        }, teacher));
        AssertYouTube(created);
        var videoLessonId = created.Int("id");

        var details = await TestApi.ExpectAsync(await _api.GetAsync($"/api/courses/{course.Id}", teacher), 200);
        AssertYouTube(FindLesson(details, videoLessonId));

        await _api.EnrollAsync(student, course);

        var learn = await TestApi.ExpectAsync(await _api.GetAsync(LearnUrl(course.Id), student.Token), 200);
        AssertYouTube(FindLesson(learn, videoLessonId));

        // الدرس النصي لا يحمل بيانات فيديو
        var text = FindLesson(learn, course.LessonId);
        Assert.Equal(JsonValueKind.Null, text.GetProperty("videoProvider").ValueKind);
        Assert.Equal(JsonValueKind.Null, text.GetProperty("embedUrl").ValueKind);
    }

    [Theory]
    [InlineData("https://example.com/video.mp4")]
    [InlineData("http://www.youtube.com/watch?v=dQw4w9WgXcQ")]
    [InlineData("https://youtube.com.evil.com/watch?v=dQw4w9WgXcQ")]
    [InlineData("https://iframe.mediadelivery.net/embed/1/a")]
    public async Task Unsupported_video_links_are_rejected(string url)
    {
        var level = (await _api.LevelIdsAsync())[0];
        var course = await _api.CreatePublishedCourseAsync(level);
        var teacher = await _api.TeacherTokenAsync();

        await TestApi.ExpectAsync(await _api.PostAsync($"/api/sections/{course.SectionId}/lessons", new
        {
            title = "فيديو",
            lessonType = "Video",
            contentUrl = url
        }, teacher), 400);
    }
}