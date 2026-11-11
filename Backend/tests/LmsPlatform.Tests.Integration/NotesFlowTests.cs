using System.Net.Http.Headers;
using System.Text;
using Xunit;

namespace LmsPlatform.Tests.Integration;

[Collection("api")]
public class NotesFlowTests
{
    private readonly TestApi _api;

    public NotesFlowTests(ApiFixture fx) => _api = new TestApi(fx);

    private static readonly byte[] PdfBytes =
        Encoding.ASCII.GetBytes("%PDF-1.4\n1 0 obj\n<< /Type /Catalog >>\nendobj\ntrailer\n<< >>\n%%EOF\n");

    private async Task<HttpResponseMessage> DeliverAsync(string teacher, int noteId, string fileName, byte[] bytes,
        string contentType, string reply = "تفضل المذكرة")
    {
        using var form = new MultipartFormDataContent();
        form.Add(new StringContent(reply), "reply");

        var file = new ByteArrayContent(bytes);
        file.Headers.ContentType = new MediaTypeHeaderValue(contentType);
        form.Add(file, "files", fileName);

        var request = new HttpRequestMessage(HttpMethod.Post, $"/api/teacher/notes/{noteId}/deliver") { Content = form };
        request.Headers.Authorization = new AuthenticationHeaderValue("Bearer", teacher);

        return await _api.Http.SendAsync(request);
    }

    [Fact]
    public async Task Request_deliver_download_and_ownership()
    {
        var level = (await _api.LevelIdsAsync())[0];
        var course = await _api.CreatePublishedCourseAsync(level);
        var student = await _api.CreateStudentAsync(level);
        var stranger = await _api.CreateStudentAsync(level);
        var teacher = await _api.TeacherTokenAsync();

        // لازم يكون مسجّل في الكورس
        await TestApi.ExpectAsync(await _api.PostAsync("/api/student/notes",
            new { courseId = course.Id, message = "محتاج مذكرة" }, student.Token), 403, "NOT_ENROLLED");

        await _api.EnrollAsync(student, course);

        var created = await TestApi.ExpectAsync(await _api.PostAsync("/api/student/notes",
            new { courseId = course.Id, message = "محتاج مذكرة" }, student.Token), 201);
        Assert.Equal("Pending", created.Str("status"));
        var noteId = created.Int("id");

        // طلب معلّق واحد لكل كورس
        await TestApi.ExpectAsync(await _api.PostAsync("/api/student/notes",
            new { courseId = course.Id }, student.Token), 409, "NOTE_ALREADY_PENDING");

        var pending = await TestApi.ExpectAsync(
            await _api.GetAsync($"/api/teacher/notes?courseId={course.Id}&status=Pending", teacher), 200);
        Assert.Contains(pending.Items(), n => n.Int("id") == noteId);

        // نوع ملف غير مسموح: يُرفض والطلب يبقى معلّقًا
        await TestApi.ExpectAsync(await DeliverAsync(teacher, noteId, "virus.exe",
            Encoding.ASCII.GetBytes("MZ-not-allowed"), "application/octet-stream"), 415);

        var delivered = await TestApi.ExpectAsync(
            await DeliverAsync(teacher, noteId, "ملخص.pdf", PdfBytes, "application/pdf"), 200);
        Assert.Equal("Delivered", delivered.Str("status"));
        Assert.Equal(1, delivered.GetProperty("files").GetArrayLength());

        // التسليم مرة ثانية مرفوض
        await TestApi.ExpectAsync(await DeliverAsync(teacher, noteId, "x.pdf", PdfBytes, "application/pdf"),
            409, "NOTE_NOT_PENDING");

        // الطالب يرى الملف ويحمّله بنفس البايتات
        var mine = await TestApi.ExpectAsync(await _api.GetAsync("/api/student/notes", student.Token), 200);
        var note = mine.Items().Single(n => n.Int("id") == noteId);
        var fileId = note.GetProperty("files").EnumerateArray().Single().Int("id");

        var download = await _api.GetAsync($"/api/student/notes/files/{fileId}", student.Token);
        Assert.Equal(200, (int)download.StatusCode);
        Assert.Equal(PdfBytes, await download.Content.ReadAsByteArrayAsync());

        // طالب آخر لا يحمّل ملف غيره
        Assert.Equal(403, (int)(await _api.GetAsync($"/api/student/notes/files/{fileId}", stranger.Token)).StatusCode);
    }

    [Fact]
    public async Task Rejecting_a_request_and_validation_of_empty_delivery()
    {
        var level = (await _api.LevelIdsAsync())[0];
        var course = await _api.CreatePublishedCourseAsync(level);
        var student = await _api.CreateStudentAsync(level);
        var teacher = await _api.TeacherTokenAsync();

        await _api.EnrollAsync(student, course);

        var created = await TestApi.ExpectAsync(await _api.PostAsync("/api/student/notes",
            new { courseId = course.Id }, student.Token), 201);
        var noteId = created.Int("id");

        // تسليم بدون ملفات
        using (var empty = new MultipartFormDataContent())
        {
            empty.Add(new StringContent("رد"), "reply");

            var request = new HttpRequestMessage(HttpMethod.Post, $"/api/teacher/notes/{noteId}/deliver") { Content = empty };
            request.Headers.Authorization = new AuthenticationHeaderValue("Bearer", teacher);

            await TestApi.ExpectAsync(await _api.Http.SendAsync(request), 400, "VALIDATION_ERROR");
        }

        var rejected = await TestApi.ExpectAsync(await _api.PatchAsync($"/api/teacher/notes/{noteId}/reject",
            new { reply = "غير متاحة حاليًا" }, teacher), 200);
        Assert.Equal("Rejected", rejected.Str("status"));

        await TestApi.ExpectAsync(await _api.PatchAsync($"/api/teacher/notes/{noteId}/reject",
            new { reply = "مرة ثانية" }, teacher), 409, "NOTE_NOT_PENDING");

        // بعد المعالجة يقدر الطالب يطلب من جديد
        await TestApi.ExpectAsync(await _api.PostAsync("/api/student/notes",
            new { courseId = course.Id }, student.Token), 201);
    }
}