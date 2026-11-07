using System.Net.Http.Headers;
using System.Text;
using Xunit;

namespace LmsPlatform.Tests.Integration;

[Collection("api")]
public class LessonFileCleanupTests
{
    private static readonly byte[] PdfBytes =
        Encoding.ASCII.GetBytes("%PDF-1.4\n1 0 obj\n<< /Type /Catalog >>\nendobj\ntrailer\n<< >>\n%%EOF\n");

    private readonly TestApi _api;
    private readonly ApiFixture _fx;

    public LessonFileCleanupTests(ApiFixture fx)
    {
        _fx = fx;
        _api = new TestApi(fx);
    }

    private int FilesCount() => Directory.Exists(_fx.LessonsFolder) ? Directory.GetFiles(_fx.LessonsFolder).Length : 0;

    private async Task<int> CreatePdfLessonAsync(string teacher, int sectionId)
    {
        var lesson = await TestApi.SuccessAsync(await _api.PostAsync($"/api/sections/{sectionId}/lessons",
            new { title = "ملف PDF", lessonType = "Pdf" }, teacher));

        return lesson.Int("id");
    }

    private async Task UploadAsync(string teacher, int lessonId)
    {
        using var form = new MultipartFormDataContent();

        var file = new ByteArrayContent(PdfBytes);
        file.Headers.ContentType = new MediaTypeHeaderValue("application/pdf");
        form.Add(file, "file", "lesson.pdf");

        var request = new HttpRequestMessage(HttpMethod.Post, $"/api/lessons/{lessonId}/file") { Content = form };
        request.Headers.Authorization = new AuthenticationHeaderValue("Bearer", teacher);

        await TestApi.SuccessAsync(await _api.Http.SendAsync(request));
    }

    private async Task<(string Teacher, TestCourse Course)> NewCourseAsync()
    {
        var level = (await _api.LevelIdsAsync())[0];
        return (await _api.TeacherTokenAsync(), await _api.CreatePublishedCourseAsync(level));
    }

    [Fact]
    public async Task Replacing_the_pdf_keeps_a_single_file()
    {
        var (teacher, course) = await NewCourseAsync();
        var lessonId = await CreatePdfLessonAsync(teacher, course.SectionId);
        var before = FilesCount();

        await UploadAsync(teacher, lessonId);
        Assert.Equal(before + 1, FilesCount());

        await UploadAsync(teacher, lessonId);
        Assert.Equal(before + 1, FilesCount());
    }

    [Fact]
    public async Task Deleting_a_lesson_deletes_its_pdf()
    {
        var (teacher, course) = await NewCourseAsync();
        var lessonId = await CreatePdfLessonAsync(teacher, course.SectionId);
        var before = FilesCount();

        await UploadAsync(teacher, lessonId);
        Assert.Equal(before + 1, FilesCount());

        await TestApi.SuccessAsync(await _api.DeleteAsync($"/api/lessons/{lessonId}", teacher));

        Assert.Equal(before, FilesCount());
    }

    [Fact]
    public async Task Converting_a_pdf_lesson_to_text_deletes_the_old_file()
    {
        var (teacher, course) = await NewCourseAsync();
        var lessonId = await CreatePdfLessonAsync(teacher, course.SectionId);
        var before = FilesCount();

        await UploadAsync(teacher, lessonId);
        Assert.Equal(before + 1, FilesCount());

        await TestApi.SuccessAsync(await _api.PutAsync($"/api/lessons/{lessonId}",
            new { title = "صار نصًا", lessonType = "Text", textContent = "<p>نص</p>" }, teacher));

        Assert.Equal(before, FilesCount());
    }

    [Fact]
    public async Task Deleting_a_section_deletes_the_pdfs_of_all_its_lessons()
    {
        var (teacher, course) = await NewCourseAsync();

        var section = await TestApi.SuccessAsync(await _api.PostAsync($"/api/courses/{course.Id}/sections",
            new { title = "قسم للحذف" }, teacher));
        var sectionId = section.Int("id");

        var first = await CreatePdfLessonAsync(teacher, sectionId);
        var second = await CreatePdfLessonAsync(teacher, sectionId);
        var before = FilesCount();

        await UploadAsync(teacher, first);
        await UploadAsync(teacher, second);
        Assert.Equal(before + 2, FilesCount());

        await TestApi.SuccessAsync(await _api.DeleteAsync($"/api/sections/{sectionId}", teacher));

        Assert.Equal(before, FilesCount());
    }
}