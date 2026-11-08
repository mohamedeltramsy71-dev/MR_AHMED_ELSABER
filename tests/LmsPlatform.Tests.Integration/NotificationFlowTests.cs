using System.Net.Http.Headers;
using System.Text;
using System.Text.Json;
using Xunit;

namespace LmsPlatform.Tests.Integration;

[Collection("api")]
public class NotificationFlowTests
{
    private static readonly byte[] PdfBytes =
        Encoding.ASCII.GetBytes("%PDF-1.4\n1 0 obj\n<< /Type /Catalog >>\nendobj\ntrailer\n<< >>\n%%EOF\n");

    private readonly TestApi _api;

    public NotificationFlowTests(ApiFixture fx) => _api = new TestApi(fx);

    private async Task<List<JsonElement>> NotificationsAsync(string token)
    {
        var page = await TestApi.ExpectAsync(await _api.GetAsync("/api/notifications?pageSize=100", token), 200);
        return page.Items().ToList();
    }

    private static List<JsonElement> Matching(IEnumerable<JsonElement> items, string type, string text)
        => items.Where(n => n.Str("type") == type && (n.Str("title") + " " + n.Str("body")).Contains(text)).ToList();

    [Fact]
    public async Task Enrolling_notifies_the_teacher_once()
    {
        var level = (await _api.LevelIdsAsync())[0];
        var course = await _api.CreatePublishedCourseAsync(level);
        var student = await _api.CreateStudentAsync(level);
        var teacher = await _api.TeacherTokenAsync();

        await _api.EnrollAsync(student, course);
        await _api.EnrollAsync(student, course);   // التكرار لا ينشئ إشعارًا ثانيًا

        var mine = Matching(await NotificationsAsync(teacher), "StudentEnrolled", student.FullName);

        Assert.Single(mine);
        Assert.Contains(course.Title, mine[0].Str("body"));
    }

    [Fact]
    public async Task Finishing_the_course_notifies_the_student_once_about_certificate_and_review()
    {
        var level = (await _api.LevelIdsAsync())[0];
        var course = await _api.CreatePublishedCourseAsync(level);
        var student = await _api.CreateStudentAsync(level);

        await _api.FinishCourseAsync(student, course);
        await _api.CompleteLessonAsync(student, course.LessonId);   // إعادة الإكمال لا تكرر الإشعارات

        var items = await NotificationsAsync(student.Token);

        Assert.Single(Matching(items, "CertificateAvailable", course.Title));
        Assert.Single(Matching(items, "ReviewRequested", course.Title));
    }

    [Fact]
    public async Task Claiming_the_certificate_notifies_the_teacher_once_with_its_number()
    {
        var level = (await _api.LevelIdsAsync())[0];
        var course = await _api.CreatePublishedCourseAsync(level);
        var student = await _api.CreateStudentAsync(level);
        var teacher = await _api.TeacherTokenAsync();

        await _api.FinishCourseAsync(student, course);

        var certificates = await TestApi.ExpectAsync(await _api.GetAsync("/api/student/certificates", student.Token), 200);
        var cert = certificates.Items().Single(c => c.Int("courseId") == course.Id);
        var number = cert.Str("certificateNumber");

        await TestApi.ExpectAsync(await _api.PostAsync($"/api/student/certificates/{cert.Int("id")}/claim", null, student.Token), 200);
        await TestApi.ExpectAsync(await _api.PostAsync($"/api/student/certificates/{cert.Int("id")}/claim", null, student.Token), 200);

        var mine = Matching(await NotificationsAsync(teacher), "CertificateClaimed", number);

        Assert.Single(mine);
        Assert.Contains(student.FullName, mine[0].Str("title"));
    }

    [Theory]
    [InlineData(true)]
    [InlineData(false)]
    public async Task Review_notifies_the_teacher_and_never_names_an_anonymous_student(bool anonymous)
    {
        var level = (await _api.LevelIdsAsync())[0];
        var course = await _api.CreatePublishedCourseAsync(level);
        var student = await _api.CreateStudentAsync(level);
        var teacher = await _api.TeacherTokenAsync();

        await _api.FinishCourseAsync(student, course);

        await TestApi.ExpectAsync(await _api.PostAsync($"/api/student/courses/{course.Id}/review",
            new { rating = 4, likedText = "جميل", isAnonymous = anonymous }, student.Token), 201);

        var reviews = (await NotificationsAsync(teacher))
            .Where(n => n.Str("type") == "ReviewSubmitted" && n.Str("title").Contains(course.Title))
            .ToList();

        Assert.Single(reviews);

        var text = reviews[0].Str("title") + " " + reviews[0].Str("body");

        if (anonymous)
        {
            Assert.Contains("طالب مجهول", text);
            Assert.DoesNotContain(student.FullName, text);
            Assert.DoesNotContain(student.UserName, text);
        }
        else
        {
            Assert.Contains(student.FullName, text);
        }
    }

    [Fact]
    public async Task Note_requests_rejections_and_deliveries_notify_the_right_person()
    {
        var level = (await _api.LevelIdsAsync())[0];
        var course = await _api.CreatePublishedCourseAsync(level);
        var student = await _api.CreateStudentAsync(level);
        var teacher = await _api.TeacherTokenAsync();

        await _api.EnrollAsync(student, course);

        var first = await TestApi.ExpectAsync(await _api.PostAsync("/api/student/notes",
            new { courseId = course.Id }, student.Token), 201);

        Assert.Single(Matching(await NotificationsAsync(teacher), "NoteRequested", student.FullName));

        await TestApi.ExpectAsync(await _api.PatchAsync($"/api/teacher/notes/{first.Int("id")}/reject",
            new { reply = "غير متاحة حاليًا" }, teacher), 200);

        Assert.Single(Matching(await NotificationsAsync(student.Token), "NoteRejected", course.Title));

        var second = await TestApi.ExpectAsync(await _api.PostAsync("/api/student/notes",
            new { courseId = course.Id }, student.Token), 201);

        using var form = new MultipartFormDataContent();
        form.Add(new StringContent("تفضل"), "reply");

        var file = new ByteArrayContent(PdfBytes);
        file.Headers.ContentType = new MediaTypeHeaderValue("application/pdf");
        form.Add(file, "files", "note.pdf");

        var request = new HttpRequestMessage(HttpMethod.Post, $"/api/teacher/notes/{second.Int("id")}/deliver") { Content = form };
        request.Headers.Authorization = new AuthenticationHeaderValue("Bearer", teacher);
        await TestApi.ExpectAsync(await _api.Http.SendAsync(request), 200);

        Assert.Single(Matching(await NotificationsAsync(student.Token), "NoteDelivered", course.Title));
    }

    [Fact]
    public async Task Chat_messages_notify_the_other_side_and_count_as_unread()
    {
        var level = (await _api.LevelIdsAsync())[0];
        var student = await _api.CreateStudentAsync(level);
        var teacher = await _api.TeacherTokenAsync();

        var conversation = await TestApi.ExpectAsync(await _api.GetAsync("/api/chat/conversation", student.Token), 200);
        var id = conversation.Int("id");

        await TestApi.ExpectAsync(await _api.PostAsync($"/api/chat/conversations/{id}/messages",
            new { content = "السلام عليكم يا أستاذ" }, student.Token), 200);

        Assert.NotEmpty(Matching(await NotificationsAsync(teacher), "ChatMessage", student.FullName));

        await TestApi.ExpectAsync(await _api.PostAsync($"/api/chat/conversations/{id}/messages",
            new { content = "وعليكم السلام" }, teacher), 200);

        Assert.NotEmpty(Matching(await NotificationsAsync(student.Token), "ChatMessage", "رد جديد من المدرس"));

        var unread = await TestApi.ExpectAsync(await _api.GetAsync("/api/chat/unread-count", student.Token), 200);
        Assert.True(unread.Int("count") >= 1);
    }

    [Fact]
    public async Task Notifications_are_private_to_their_owner()
    {
        var level = (await _api.LevelIdsAsync())[0];
        var course = await _api.CreatePublishedCourseAsync(level);
        var student = await _api.CreateStudentAsync(level);
        var teacher = await _api.TeacherTokenAsync();

        await _api.EnrollAsync(student, course);

        var notification = Matching(await NotificationsAsync(teacher), "StudentEnrolled", student.FullName).Single();
        var id = notification.GetProperty("id").GetInt64();

        // الطالب لا يلمس إشعار المدرس (404 كي لا تُكشف الأرقام)
        Assert.Equal(404, (int)(await _api.PatchAsync($"/api/notifications/{id}/read", null, student.Token)).StatusCode);
        Assert.Equal(404, (int)(await _api.DeleteAsync($"/api/notifications/{id}", student.Token)).StatusCode);

        // المدرس يقدر
        await TestApi.SuccessAsync(await _api.PatchAsync($"/api/notifications/{id}/read", null, teacher));

        var after = Matching(await NotificationsAsync(teacher), "StudentEnrolled", student.FullName).Single();
        Assert.True(after.Bool("isRead"));
    }
}