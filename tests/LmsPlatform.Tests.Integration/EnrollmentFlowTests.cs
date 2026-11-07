using Xunit;

namespace LmsPlatform.Tests.Integration;

[Collection("api")]
public class EnrollmentFlowTests
{
    private readonly TestApi _api;

    public EnrollmentFlowTests(ApiFixture fx) => _api = new TestApi(fx);

    [Fact]
    public async Task Wrong_code_is_rejected_and_the_right_code_enrolls_only_once()
    {
        var level = (await _api.LevelIdsAsync())[0];
        var course = await _api.CreatePublishedCourseAsync(level);
        var student = await _api.CreateStudentAsync(level);

        var wrong = await TestApi.ExpectAsync(await _api.PostAsync($"/api/student/courses/{course.Id}/enroll",
            new { accessCode = "AAAA-AAAA" }, student.Token), 400, "INVALID_ACCESS_CODE");
        Assert.Equal(4, wrong.Int("attemptsLeft"));

        // الكود بحروف صغيرة ومسافة بدل الشرطة يُقبل (تطبيع)
        var typed = course.AccessCode.ToLowerInvariant().Replace("-", " ");
        var first = await TestApi.ExpectAsync(await _api.PostAsync($"/api/student/courses/{course.Id}/enroll",
            new { accessCode = typed }, student.Token), 200);
        Assert.False(first.Bool("alreadyEnrolled"));

        var again = await _api.EnrollAsync(student, course);
        Assert.True(again.Bool("alreadyEnrolled"));
        Assert.Equal(first.Int("enrollmentId"), again.Int("enrollmentId"));

        var mine = await _api.GetAsync("/api/student/my-courses", student.Token);
        Assert.Contains(course.Title, await mine.Content.ReadAsStringAsync());
    }

    [Fact]
    public async Task Five_wrong_codes_lock_the_student_even_for_the_right_code()
    {
        var level = (await _api.LevelIdsAsync())[0];
        var course = await _api.CreatePublishedCourseAsync(level);
        var student = await _api.CreateStudentAsync(level);

        for (var i = 1; i <= 5; i++)
        {
            var wrong = await TestApi.ExpectAsync(await _api.PostAsync($"/api/student/courses/{course.Id}/enroll",
                new { accessCode = "ZZZZ-ZZZZ" }, student.Token), 400, "INVALID_ACCESS_CODE");
            Assert.Equal(5 - i, wrong.Int("attemptsLeft"));
        }

        await TestApi.ExpectAsync(await _api.PostAsync($"/api/student/courses/{course.Id}/enroll",
            new { accessCode = "ZZZZ-ZZZZ" }, student.Token), 429, "ACCESS_CODE_LOCKED");

        await TestApi.ExpectAsync(await _api.PostAsync($"/api/student/courses/{course.Id}/enroll",
            new { accessCode = course.AccessCode }, student.Token), 429, "ACCESS_CODE_LOCKED");
    }

    [Fact]
    public async Task Joining_by_code_only_works_and_an_unpublished_course_code_is_invalid()
    {
        var level = (await _api.LevelIdsAsync())[0];
        var teacher = await _api.TeacherTokenAsync();

        var open = await _api.CreatePublishedCourseAsync(level);
        var closed = await _api.CreatePublishedCourseAsync(level);
        await TestApi.SuccessAsync(await _api.PatchAsync($"/api/courses/{closed.Id}/unpublish", null, teacher));

        var student = await _api.CreateStudentAsync(level);

        var joined = await TestApi.ExpectAsync(await _api.PostAsync("/api/student/courses/join",
            new { accessCode = open.AccessCode }, student.Token), 200);
        Assert.Equal(open.Id, joined.Int("courseId"));

        await TestApi.ExpectAsync(await _api.PostAsync("/api/student/courses/join",
            new { accessCode = closed.AccessCode }, student.Token), 400, "INVALID_ACCESS_CODE");
    }

    [Fact]
    public async Task Finishing_the_course_issues_a_certificate_that_is_verifiable_only_after_claiming()
    {
        var level = (await _api.LevelIdsAsync())[0];
        var course = await _api.CreatePublishedCourseAsync(level);
        var student = await _api.CreateStudentAsync(level);
        var teacher = await _api.TeacherTokenAsync();

        await _api.EnrollAsync(student, course);

        var done = await _api.CompleteLessonAsync(student, course.LessonId);
        Assert.Equal(100, done.Num("progressPercent"));
        Assert.True(done.Bool("courseCompleted"));
        Assert.True(done.Bool("certificateAvailable"));

        // إعادة الإكمال آمنة ولا تكرر شيئًا
        var again = await _api.CompleteLessonAsync(student, course.LessonId);
        Assert.True(again.Bool("courseCompleted"));

        var certificates = await TestApi.ExpectAsync(await _api.GetAsync("/api/student/certificates", student.Token), 200);
        var cert = certificates.Items().Single(c => c.Int("courseId") == course.Id);
        Assert.Equal("Available", cert.Str("status"));
        Assert.True(cert.Bool("canClaim"));
        Assert.False(cert.Bool("needsReview"));
        var number = cert.Str("certificateNumber");

        // قبل الاستلام: ليست شهادة فعلية
        await TestApi.ExpectAsync(await _api.GetAsync($"/api/certificates/verify/{number}"), 404);

        var claimed = await TestApi.ExpectAsync(await _api.PostAsync($"/api/student/certificates/{cert.Int("id")}/claim", null, student.Token), 200);
        Assert.Equal("Claimed", claimed.Str("status"));

        // بعد الاستلام: التحقق العام (بدون توكن) يرجّع الاسم
        var verify = await TestApi.ExpectAsync(await _api.GetAsync($"/api/certificates/verify/{number}"), 200);
        Assert.Equal(student.FullName, verify.Str("studentName"));

        // المدرس يشوف الطالب بتقدّم 100%
        var students = await _api.GetAsync($"/api/courses/{course.Id}/students", teacher);
        var text = await students.Content.ReadAsStringAsync();
        Assert.Equal(200, (int)students.StatusCode);
        Assert.Contains(student.FullName, text);
        Assert.Contains("\"progressPercent\":100", text);
    }

    [Fact]
    public async Task Student_must_be_enrolled_to_complete_lessons()
    {
        var level = (await _api.LevelIdsAsync())[0];
        var course = await _api.CreatePublishedCourseAsync(level);
        var outsider = await _api.CreateStudentAsync(level);

        await TestApi.ExpectAsync(await _api.PostAsync($"/api/student/lessons/{course.LessonId}/complete", null, outsider.Token),
            403, "NOT_ENROLLED");
    }
}