# مرجع الباك إند — منصة الكورسات التعليمية (LmsPlatform)

> **ASP.NET Core 8 Web API + EF Core + SQL Server + SignalR + JWT** — Clean Architecture
> هذا الملف مرجع التنفيذ للباك إند، وهو مطابق لوثيقة `teacher-platform-spec.pdf` (الإصدار 1.2).
> **آخر تحديث: 2026-11-11** — الباك إند (الكود) **مكتمل**: المراحل 1 إلى 8 تمّت (263 اختبار وحدة و140 اختبار تكامل ناجحة، و102 مسار REST). المتبقي: قرارات (Bunny، QuestPDF)، الفرونت، والنشر (المرحلة 9).

## طريقة الاستخدام

- كل عنصر عليه مربع أبيض ⬜ = **لم يكتمل بعد**، ومربع أخضر 🟩 = **مكتمل**.
- للعد السريع: ابحث في الملف عن `⬜` وسيظهر لك عدد المتبقي، وعن `🟩` لعدد المنجز (في VS Code: `Ctrl+F`).
- شجرة الملفات (القسم 1) تتبع **إنشاء الملفات**، وباقي الأقسام تتبع **السلوك**: الـ Endpoints والقواعد والتحقق والاختبارات والنشر.
- في جدول الاختبارات (القسم 16): 🟩 = الجزء الذي يخص الباك مؤكَّد (باختبار آلي أو تجربة يدوية). والصفوف التي تحتاج الواجهة (Angular) أو النشر ظلّت ⬜ أو عليها ملاحظة بما تبقّى.

---

## ملخص الحالة والمتبقي

### الباك إند (الكود)

**مكتمل.** لا توجد ميزة ناقصة في الباك مقابل المواصفات. فُحصت المسارات: الـ 101 موثَّقة كلها موجودة، ومعها مسار إضافي هو `PATCH /api/quizzes/{id}/unpublish`.

### متبقٍّ على الباك (ليس كودًا جديدًا في الغالب)

- ⬜ **توقيع روابط Bunny** (Token Authentication): ينتظر حساب Bunny ومفتاحه. الواجهة لا تتغير لأن `contentUrl` يبقى نفس الحقل.
- ⬜ **ترخيص QuestPDF**: قرار تجاري قبل الإنتاج (النسخة المجانية لها شروط حسب إيراد الجهة).
- ⬜ **CSP** (Content-Security-Policy): تُصمَّم على ملفات الـ Angular الفعلية وإطار Bunny، بعد بناء الفرونت.
- ⬜ **تجارب يدوية متبقية:** مرفق إيميل المذكرة، وفشل SMTP مؤقت (إعادة المحاولة)، وإرسال الطابور بعد إعادة التشغيل، وتسليم الكويز بعد انتهاء الوقت (مع الواجهة)، وأداء قائمة 1000 طالب.
- ⬜ **اختياري (غير مطلوب للإطلاق):** بيانات تجريبية في Development، وقوالب إيميل مخصصة لكل حدث (حاليًا قالب افتراضي واحد)، وتنظيف دوري لجداول الإيميل والإشعارات والتوكنات، وإعادة حساب التقدّم عند **إضافة** درس لكورس منشور (تتحدث الآن عند أول إكمال)، واختبارات تكامل للكويزات والشات.

### الفرونت (Angular)

- ⬜ القسم 10 (`RealtimeService` والـ Stores وإعادة الاتصال وإغلاق الاتصال عند الخروج).
- ⬜ صفوف القسم 16 الخاصة بالواجهة (التحويلات واللغة والموبايل وإعادة الاتصال وتحديث التبويبات).
- ⬜ اختبارات Angular (Guards وInterceptors وStores).
- المرجع: `FRONTEND_GUIDE.md` و`docs/swagger.json` و`docs/routes.md`.

### النشر (المرحلة 9)

- ⬜ `appsettings.Production.json` على السيرفر، والخطوات في 17.2، وفحوصات ما بعد النشر في 17.4، والنسخ الاحتياطي والمراقبة في 17.5 و14، وسكريبت الـ Migrations (ملحق ب).

---

## 1) هيكل المشروع (Structure)

```text
LmsPlatform/
├── 🟩 LmsPlatform.sln
├── 🟩 .gitignore
├── 🟩 global.json   # تثبيت SDK 8
├── 🟩 README.md
├── 🟩 PROGRESS.md   # حالة التنفيذ
├── 🟩 FRONTEND_GUIDE.md   # دليل ربط الفرونت
├── docs/
│   ├── 🟩 swagger.json   # عقد الـ API (يُولَّد بالسكريبت)
│   └── 🟩 routes.md   # فهرس المسارات (102)
├── scripts/
│   └── 🟩 export-api-contract.ps1
├── src/
│   ├── 🟩 LmsPlatform.Domain/
│   │   ├── Common/
│   │   │   ├── 🟩 BaseEntity.cs   # Id + CreatedAt
│   │   │   └── 🟩 ISoftDeletable.cs   # IsDeleted
│   │   ├── Enums/
│   │   │   ├── 🟩 UserRole.cs
│   │   │   ├── 🟩 LessonType.cs
│   │   │   ├── 🟩 QuestionType.cs
│   │   │   ├── 🟩 NoteStatus.cs
│   │   │   ├── 🟩 CertificateStatus.cs
│   │   │   ├── 🟩 EmailStatus.cs
│   │   │   └── 🟩 NotificationType.cs
│   │   └── Entities/
│   │       ├── 🟩 User.cs
│   │       ├── 🟩 Level.cs
│   │       ├── 🟩 RefreshToken.cs
│   │       ├── 🟩 Course.cs
│   │       ├── 🟩 Section.cs
│   │       ├── 🟩 Lesson.cs
│   │       ├── 🟩 Quiz.cs
│   │       ├── 🟩 Question.cs
│   │       ├── 🟩 QuestionOption.cs
│   │       ├── 🟩 QuizAttempt.cs
│   │       ├── 🟩 AttemptAnswer.cs
│   │       ├── 🟩 Enrollment.cs
│   │       ├── 🟩 LessonProgress.cs
│   │       ├── 🟩 Certificate.cs
│   │       ├── 🟩 CourseReview.cs
│   │       ├── 🟩 NoteRequest.cs
│   │       ├── 🟩 NoteRequestFile.cs
│   │       ├── 🟩 Conversation.cs
│   │       ├── 🟩 ChatMessage.cs
│   │       ├── 🟩 Notification.cs
│   │       └── 🟩 EmailOutbox.cs
│   ├── 🟩 LmsPlatform.Application/
│   │   ├── Common/
│   │   │   ├── 🟩 PagedResult.cs
│   │   │   ├── 🟩 ErrorCodes.cs
│   │   │   ├── Exceptions/
│   │   │   │   ├── 🟩 AppException.cs
│   │   │   │   ├── 🟩 NotFoundException.cs
│   │   │   │   ├── 🟩 ForbiddenException.cs
│   │   │   │   ├── 🟩 ConflictException.cs
│   │   │   │   └── 🟩 ValidationFailedException.cs
│   │   │   └── Mapping/
│   │   │       └── 🟩 MappingConfig.cs   # غير مطلوب: المابينج يدوي بـ Select
│   │   ├── Options/
│   │   │   ├── 🟩 JwtOptions.cs
│   │   │   ├── 🟩 EmailOptions.cs
│   │   │   ├── 🟩 StorageOptions.cs
│   │   │   ├── 🟩 AppOptions.cs
│   │   │   ├── 🟩 CourseCodeOptions.cs
│   │   │   └── 🟩 SeedOptions.cs
│   │   ├── Interfaces/
│   │   │   ├── 🟩 IAppDbContext.cs
│   │   │   ├── 🟩 ICurrentUser.cs
│   │   │   ├── 🟩 IDateTimeProvider.cs
│   │   │   ├── 🟩 ITokenService.cs
│   │   │   ├── 🟩 IAuthService.cs
│   │   │   ├── 🟩 ILevelService.cs
│   │   │   ├── 🟩 IStudentService.cs
│   │   │   ├── 🟩 ICourseService.cs
│   │   │   ├── 🟩 ICourseAccessService.cs
│   │   │   ├── 🟩 ISectionService.cs
│   │   │   ├── 🟩 ILessonService.cs
│   │   │   ├── 🟩 IEnrollmentService.cs
│   │   │   ├── 🟩 IProgressService.cs
│   │   │   ├── 🟩 IQuizService.cs
│   │   │   ├── 🟩 IQuizAttemptService.cs
│   │   │   ├── 🟩 IReviewService.cs
│   │   │   ├── 🟩 ICertificateService.cs
│   │   │   ├── 🟩 ICertificatePdfGenerator.cs
│   │   │   ├── 🟩 INoteService.cs
│   │   │   ├── 🟩 IChatService.cs
│   │   │   ├── 🟩 INotificationService.cs
│   │   │   ├── 🟩 IRealtimeNotifier.cs
│   │   │   ├── 🟩 IPresenceTracker.cs
│   │   │   ├── 🟩 IEmailSender.cs
│   │   │   ├── 🟩 IEmailQueue.cs
│   │   │   ├── 🟩 IEmailTemplateRenderer.cs
│   │   │   ├── 🟩 IFileStorage.cs
│   │   │   ├── 🟩 IDashboardService.cs
│   │   │   └── 🟩 IProfileService.cs
│   │   ├── DTOs/
│   │   │   ├── Auth/
│   │   │   │   ├── 🟩 LoginRequest.cs
│   │   │   │   ├── 🟩 LoginResponse.cs
│   │   │   │   ├── 🟩 RefreshRequest.cs
│   │   │   │   ├── 🟩 ChangePasswordRequest.cs
│   │   │   │   └── 🟩 UserDto.cs
│   │   │   ├── Levels/
│   │   │   │   ├── 🟩 LevelDto.cs
│   │   │   │   └── 🟩 UpsertLevelRequest.cs
│   │   │   ├── Students/
│   │   │   │   ├── 🟩 StudentFilter.cs
│   │   │   │   ├── 🟩 StudentListItemDto.cs
│   │   │   │   ├── 🟩 StudentDetailsDto.cs
│   │   │   │   ├── 🟩 CreateStudentRequest.cs
│   │   │   │   ├── 🟩 UpdateStudentRequest.cs
│   │   │   │   ├── 🟩 ChangeLevelRequest.cs
│   │   │   │   ├── 🟩 SetStatusRequest.cs
│   │   │   │   └── 🟩 ResetPasswordRequest.cs
│   │   │   ├── Courses/
│   │   │   │   ├── 🟩 CourseFilter.cs
│   │   │   │   ├── 🟩 CourseListItemDto.cs
│   │   │   │   ├── 🟩 CourseDetailsDto.cs
│   │   │   │   ├── 🟩 CreateCourseRequest.cs
│   │   │   │   ├── 🟩 UpdateCourseRequest.cs
│   │   │   │   ├── 🟩 CourseSettingsRequest.cs
│   │   │   │   ├── 🟩 AccessCodeDto.cs
│   │   │   │   ├── 🟩 CourseStudentDto.cs
│   │   │   │   ├── 🟩 SectionDto.cs
│   │   │   │   ├── 🟩 UpsertSectionRequest.cs
│   │   │   │   ├── 🟩 LessonDto.cs
│   │   │   │   ├── 🟩 UpsertLessonRequest.cs
│   │   │   │   └── 🟩 ReorderItem.cs
│   │   │   ├── StudentCourses/
│   │   │   │   ├── 🟩 ExploreItemDto.cs
│   │   │   │   ├── 🟩 StudentCourseDetailsDto.cs
│   │   │   │   ├── 🟩 JoinCourseRequest.cs
│   │   │   │   ├── 🟩 EnrollResultDto.cs
│   │   │   │   ├── 🟩 MyCourseDto.cs
│   │   │   │   ├── 🟩 LearnDto.cs
│   │   │   │   ├── 🟩 LessonCompleteResultDto.cs
│   │   │   │   ├── 🟩 UpdatePositionRequest.cs
│   │   │   │   └── 🟩 StudentHomeDto.cs
│   │   │   ├── Quizzes/
│   │   │   │   ├── 🟩 QuizDto.cs
│   │   │   │   ├── 🟩 UpsertQuizRequest.cs
│   │   │   │   ├── 🟩 QuestionDto.cs
│   │   │   │   ├── 🟩 UpsertQuestionRequest.cs
│   │   │   │   ├── 🟩 OptionDto.cs
│   │   │   │   ├── 🟩 QuizAttemptListItemDto.cs
│   │   │   │   ├── 🟩 QuizAttemptsSummaryDto.cs
│   │   │   │   ├── 🟩 StudentQuizDto.cs
│   │   │   │   ├── 🟩 StartAttemptResponse.cs
│   │   │   │   ├── 🟩 SubmitAttemptRequest.cs
│   │   │   │   └── 🟩 AttemptResultDto.cs
│   │   │   ├── Certificates/
│   │   │   │   ├── 🟩 CertificateDto.cs
│   │   │   │   ├── 🟩 TeacherCertificateDto.cs
│   │   │   │   ├── 🟩 VerifyCertificateDto.cs
│   │   │   │   └── 🟩 CertificateFilter.cs
│   │   │   ├── Notes/
│   │   │   │   ├── 🟩 CreateNoteRequest.cs
│   │   │   │   ├── 🟩 NoteRequestDto.cs
│   │   │   │   ├── 🟩 NoteFileDto.cs
│   │   │   │   ├── 🟩 DeliverNoteRequest.cs
│   │   │   │   ├── 🟩 RejectNoteRequest.cs
│   │   │   │   └── 🟩 NoteFilter.cs
│   │   │   ├── Reviews/
│   │   │   │   ├── 🟩 UpsertReviewRequest.cs
│   │   │   │   ├── 🟩 ReviewDto.cs
│   │   │   │   ├── 🟩 TeacherReviewDto.cs
│   │   │   │   ├── 🟩 PendingReviewDto.cs
│   │   │   │   ├── 🟩 ReviewFilter.cs
│   │   │   │   └── 🟩 ReviewSummaryDto.cs
│   │   │   ├── Chat/
│   │   │   │   ├── 🟩 ConversationDto.cs
│   │   │   │   ├── 🟩 ChatMessageDto.cs
│   │   │   │   └── 🟩 SendMessageRequest.cs
│   │   │   ├── Notifications/
│   │   │   │   └── 🟩 NotificationDto.cs
│   │   │   ├── Dashboard/
│   │   │   │   └── 🟩 TeacherDashboardDto.cs
│   │   │   └── Profile/
│   │   │       ├── 🟩 ProfileDto.cs
│   │   │       └── 🟩 UpdateProfileRequest.cs
│   │   ├── Validators/
│   │   │   ├── 🟩 LoginRequestValidator.cs
│   │   │   ├── 🟩 ChangePasswordRequestValidator.cs
│   │   │   ├── 🟩 UpsertLevelRequestValidator.cs
│   │   │   ├── 🟩 CreateStudentRequestValidator.cs
│   │   │   ├── 🟩 UpdateStudentRequestValidator.cs
│   │   │   ├── 🟩 ResetPasswordRequestValidator.cs
│   │   │   ├── 🟩 CreateCourseRequestValidator.cs
│   │   │   ├── 🟩 UpdateCourseRequestValidator.cs
│   │   │   ├── 🟩 UpsertSectionRequestValidator.cs
│   │   │   ├── 🟩 UpsertLessonRequestValidator.cs
│   │   │   ├── 🟩 JoinCourseRequestValidator.cs
│   │   │   ├── 🟩 UpsertQuizRequestValidator.cs
│   │   │   ├── 🟩 UpsertQuestionRequestValidator.cs
│   │   │   ├── 🟩 SubmitAttemptRequestValidator.cs
│   │   │   ├── 🟩 CreateNoteRequestValidator.cs
│   │   │   ├── 🟩 DeliverNoteRequestValidator.cs
│   │   │   ├── 🟩 UpsertReviewRequestValidator.cs
│   │   │   ├── 🟩 SendMessageRequestValidator.cs
│   │   │   └── 🟩 UpdateProfileRequestValidator.cs
│   │   ├── Services/
│   │   │   ├── 🟩 AuthService.cs
│   │   │   ├── 🟩 LevelService.cs
│   │   │   ├── 🟩 StudentService.cs
│   │   │   ├── 🟩 CourseService.cs
│   │   │   ├── 🟩 CourseAccessService.cs
│   │   │   ├── 🟩 SectionService.cs
│   │   │   ├── 🟩 LessonService.cs
│   │   │   ├── 🟩 EnrollmentService.cs
│   │   │   ├── 🟩 ProgressService.cs
│   │   │   ├── 🟩 QuizService.cs
│   │   │   ├── 🟩 QuizAttemptService.cs
│   │   │   ├── 🟩 ReviewService.cs
│   │   │   ├── 🟩 CertificateService.cs
│   │   │   ├── 🟩 NoteService.cs
│   │   │   ├── 🟩 ChatService.cs
│   │   │   ├── 🟩 NotificationService.cs
│   │   │   ├── 🟩 DashboardService.cs
│   │   │   └── 🟩 ProfileService.cs
│   │   └── 🟩 DependencyInjection.cs   # يسجّل كل الخدمات تلقائيًا
│   ├── 🟩 LmsPlatform.Infrastructure/
│   │   ├── Persistence/
│   │   │   ├── 🟩 AppDbContext.cs
│   │   │   ├── 🟩 DbSeeder.cs
│   │   │   ├── Configurations/
│   │   │   │   ├── 🟩 UserConfiguration.cs
│   │   │   │   ├── 🟩 LevelConfiguration.cs
│   │   │   │   ├── 🟩 RefreshTokenConfiguration.cs
│   │   │   │   ├── 🟩 CourseConfiguration.cs
│   │   │   │   ├── 🟩 SectionConfiguration.cs
│   │   │   │   ├── 🟩 LessonConfiguration.cs
│   │   │   │   ├── 🟩 QuizConfiguration.cs
│   │   │   │   ├── 🟩 QuestionConfiguration.cs
│   │   │   │   ├── 🟩 QuestionOptionConfiguration.cs
│   │   │   │   ├── 🟩 QuizAttemptConfiguration.cs
│   │   │   │   ├── 🟩 AttemptAnswerConfiguration.cs
│   │   │   │   ├── 🟩 EnrollmentConfiguration.cs
│   │   │   │   ├── 🟩 LessonProgressConfiguration.cs
│   │   │   │   ├── 🟩 CertificateConfiguration.cs
│   │   │   │   ├── 🟩 CourseReviewConfiguration.cs
│   │   │   │   ├── 🟩 NoteRequestConfiguration.cs
│   │   │   │   ├── 🟩 NoteRequestFileConfiguration.cs
│   │   │   │   ├── 🟩 ConversationConfiguration.cs
│   │   │   │   ├── 🟩 ChatMessageConfiguration.cs
│   │   │   │   ├── 🟩 NotificationConfiguration.cs
│   │   │   │   └── 🟩 EmailOutboxConfiguration.cs
│   │   │   └── Migrations/   # يولّدها EF Core
│   │   ├── Services/
│   │   │   ├── 🟩 JwtTokenService.cs
│   │   │   ├── 🟩 DateTimeProvider.cs
│   │   │   ├── 🟩 LocalFileStorage.cs
│   │   │   ├── 🟩 SmtpEmailSender.cs
│   │   │   ├── 🟩 EmailQueue.cs
│   │   │   ├── 🟩 EmailTemplateRenderer.cs
│   │   │   └── 🟩 CertificatePdfGenerator.cs   # تصميم الشهادة داخله
│   │   ├── Background/
│   │   │   └── 🟩 EmailOutboxWorker.cs
│   │   ├── EmailTemplates/
│   │   │   ├── 🟩 _layout.html   # الهيكل الموحّد (RTL)
│   │   │   ├── 🟩 _default.html   # القالب الافتراضي لكل الأحداث (النص والزر من الكود)
│   │   │   └── ⬜ {Event}.html   # اختياري: تصميم خاص لحدث بعينه (StudentEnrolled، ChatToTeacher...) ويُستخدم تلقائيًا لو وُجد
│   │   ├── Assets/
│   │   │   └── Fonts/
│   │   │       ├── 🟩 Cairo-Regular.ttf
│   │   │       └── 🟩 Cairo-Bold.ttf
│   │   └── 🟩 DependencyInjection.cs
│   └── ⬜ LmsPlatform.API/
│       ├── Controllers/
│       │   ├── 🟩 AuthController.cs   # /api/auth
│       │   ├── 🟩 LevelsController.cs   # /api/levels
│       │   ├── 🟩 StudentsController.cs   # /api/students
│       │   ├── 🟩 CoursesController.cs   # /api/courses
│       │   ├── 🟩 SectionsController.cs   # /api/sections
│       │   ├── 🟩 LessonsController.cs   # /api/lessons
│       │   ├── 🟩 QuizzesController.cs   # /api/quizzes
│       │   ├── 🟩 QuestionsController.cs   # /api/questions
│       │   ├── 🟩 StudentCoursesController.cs   # /api/student/courses + lessons
│       │   ├── 🟩 StudentQuizzesController.cs   # /api/student/quizzes + attempts
│       │   ├── 🟩 CertificatesController.cs   # /api/student|teacher/certificates + verify
│       │   ├── 🟩 NotesController.cs   # /api/student|teacher/notes
│       │   ├── 🟩 ReviewsController.cs   # /api/student|teacher/reviews
│       │   ├── 🟩 ChatController.cs   # /api/chat
│       │   ├── 🟩 NotificationsController.cs   # /api/notifications
│       │   ├── 🟩 DashboardController.cs   # /api/teacher/dashboard
│       │   ├── 🟩 ProfileController.cs   # /api/profile
│       │   └── 🟩 HealthController.cs   # /health
│       ├── Hubs/
│       │   ├── 🟩 AppHub.cs   # /hubs/app
│       │   ├── 🟩 PresenceTracker.cs
│       │   ├── 🟩 SignalRRealtimeNotifier.cs
│       │   └── 🟩 UserIdProvider.cs
│       ├── Middleware/
│       │   ├── 🟩 ExceptionHandlingMiddleware.cs
│       │   ├── 🟩 SecurityHeadersMiddleware.cs
│       │   └── 🟩 MustChangePasswordMiddleware.cs
│       ├── Services/
│       │   └── 🟩 CurrentUser.cs
│       ├── Extensions/
│       │   ├── 🟩 JwtExtensions.cs   # JWT + SignalR access_token
│       │   ├── 🟩 RateLimitingExtensions.cs
│       │   ├── 🟩 SwaggerExtensions.cs
│       │   ├── 🟩 WebApplicationExtensions.cs   # (المنطق نفسه داخل Program.cs)
│       │   ├── 🟩 SpaFallback.cs   # index.html لمسارات Angular فقط
│       │   └── 🟩 StaticCachePolicy.cs   # كاش حسب نوع الملف
│       ├── DevTools/
│       │   └── 🟩 hub-test.html   # صفحة اختبار الـ Hub (Development فقط)
│       ├── wwwroot/   # build الـ Angular + uploads/ العام
│       ├── App_Data/   # ملفات خاصة + logs (لا تُرفع على Git)
│       ├── 🟩 appsettings.json   # قيم أساسية بلا أسرار
│       ├── 🟩 appsettings.Development.json
│       ├── 🟩 appsettings.Production.example.json
│       ├── ⬜ appsettings.Production.json   # على السيرفر فقط عند النشر
│       ├── 🟩 web.config   # IIS: WebSocket + حد الرفع 30 MB
│       └── 🟩 Program.cs
└── tests/
    ├── 🟩 LmsPlatform.Tests.Unit/   # 263 اختبار
    │   ├── 🟩 ProgressCalculationTests.cs
    │   ├── 🟩 QuizGradingTests.cs
    │   ├── 🟩 CourseCodeTests.cs
    │   ├── 🟩 CertificateEligibilityTests.cs
    │   └── 🟩 EmailThrottleTests.cs
    └── 🟩 LmsPlatform.Tests.Integration/   # 140 اختبار
        ├── Support/
        │   ├── 🟩 ApiFixture.cs
        │   └── 🟩 TestApi.cs
        ├── 🟩 AuthorizationTests.cs
        ├── 🟩 LevelAccessTests.cs
        ├── 🟩 EnrollmentFlowTests.cs
        ├── 🟩 ReviewFlowTests.cs
        ├── 🟩 NotesFlowTests.cs
        ├── 🟩 LessonFileCleanupTests.cs
        ├── 🟩 SpaHostingTests.cs
        ├── 🟩 NotificationFlowTests.cs
        ├── 🟩 CourseRulesTests.cs
        └── 🟩 ContractShapeTests.cs
```

## 2) مراحل تنفيذ الباك إند

- 🟩 **1. الأساس** — الـ Solution والطبقات، Entities، `AppDbContext` والـ Configurations، أول Migration، Seed للمدرس والمستويات
- 🟩 **2. المصادقة والطلاب** — Auth (JWT + Refresh)، Levels، Students _(مكتملة؛ Rate Limiting وإيميل الترحيب اتنفّذوا في المرحلتين 8 و7)_
- 🟩 **3. الكورسات** — Courses، Sections، Lessons، رفع الملفات، كود الدخول، Explore والانضمام بالكود _(مكتملة واتجرّبت وعليها اختبارات تكامل؛ المؤجّل خارج الكود: توقيع روابط Bunny)_
- 🟩 **4. التعلّم والتقدّم** — Progress، قواعد الإنهاء _(مكتملة واتجرّبت: learn وcomplete وposition وhome وشروط الإنهاء)_
- 🟩 **5. الاختبارات والشهادات** — Quizzes وAttempts وتصحيحها، Certificates وتوليد PDF، Reviews _(مكتملة بما فيها الإشعارات)_
- 🟩 **6. الوقت الفعلي** — `AppHub`، الشات، الإشعارات _(مكتملة واتجرّبت لحظيًا، وإشعارات كل الأحداث عليها اختبارات تكامل)_
- 🟩 **7. الإيميلات والمذكرات** — `EmailOutbox` والـ Worker والقوالب، Notes _(مكتملة وعليها اختبارات؛ يبقى تجربة إيميل المرفق يدويًا)_
- 🟩 **8. لوحة التحكم والتجهيز** — Dashboard، Rate Limiting، Logging، اختبارات _(مكتملة: 8.1 لوحة التحكم والملف الشخصي و`/health`، 8.2 الأمان والسجلات، 8.3 Rate Limiting، 8.4 تجهيز الإنتاج، 8.5 اختبارات التكامل، 8.6 التجهيز قبل الفرونت: تقديم الـ Angular وREADME وتصدير العقد و`FRONTEND_GUIDE.md`)_
- ⬜ **9. النشر** — إعداد الاستضافة وSQL Server وSMTP وSSL، ديبلوي (Angular داخل wwwroot) + CSP + توقيع روابط Bunny + ترخيص QuestPDF _(بعد الفرونت)_

## 3) قرارات معمارية وقواعد عامة

- 🟩 **الاعتماديات:** `Domain` بلا اعتماديات ← `Application` يعتمد على `Domain` فقط (يستخدم `IAppDbContext` بدل الاعتماد على Infrastructure) ← `Infrastructure` و`API` يعتمدان على `Application`.
- 🟩 **لا Repositories:** الخدمات تستعلم عن `IAppDbContext` مباشرة (`AsNoTracking` للقراءة، و`Select` إلى DTO) لتبسيط الكود وتخفيف الذاكرة (512 MB).
- 🟩 **الـ Push اللحظي:** الخدمات تنادي `IRealtimeNotifier` (واجهة في Application) وتنفيذها `SignalRRealtimeNotifier` في طبقة API لأنه يحتاج `IHubContext<AppHub>`.
- 🟩 **القفل المؤقت** لمحاولات الدخول الخاطئة ومحاولات كود الكورس يُخزَّن في `IMemoryCache` (لا يوجد جدول له)، فيُصفَّر عند Recycle؛ لذلك يوجد أيضًا `Rate Limiting` كحماية إضافية.
- 🟩 **الإيميلات** لا تُرسل داخل الـ Request؛ تُكتب في `EmailOutbox` ثم `EmailOutboxWorker` يرسلها (حتى 5 محاولات).
- 🟩 **الملفات الخاصة** (دروس PDF، مرفقات الشات، المذكرات) تُحفظ في `App_Data/private` وتُقدَّم فقط عبر Endpoints تتحقق من الصلاحية والملكية. (الشهادة تُولَّد عند الطلب ولا تُحفظ.)
- 🟩 **Soft Delete** عبر `IsDeleted` مع Global Query Filter على `Users` و`Courses`.
- 🟩 **الـ Enums** تُخزَّن `tinyint` (`HasConversion<byte>()`) وتُرسل في الـ JSON كنصوص.
- 🟩 **كل Endpoint** يتحقق من الدور **ومن ملكية المورد** (الطالب لا يرى محاولة أو ملف أو تسجيل غيره). مغطّى باختبارات التكامل على المسارات الحساسة.
- 🟩 **الأخطاء** تمر عبر `ExceptionHandlingMiddleware` وتخرج `ProblemDetails` مع `code` ثابت من `ErrorCodes`.

## 4) الحزم (NuGet) و`Program.cs`

|     | الحزمة                                               | الاستخدام                                                              |
| --- | ---------------------------------------------------- | ---------------------------------------------------------------------- |
| 🟩  | `Microsoft.EntityFrameworkCore.SqlServer` + `.Tools` | الاتصال بـ SQL Server والـ Migrations                                  |
| 🟩  | `Microsoft.AspNetCore.Authentication.JwtBearer`      | المصادقة بـ JWT (تشمل SignalR)                                         |
| 🟩  | `FluentValidation.AspNetCore`                        | التحقق من المدخلات                                                     |
| 🟩  | `Mapster` أو `AutoMapper`                            | التحويل بين Entities و DTOs (مثبّتة، والتحويل فعليًا يدوي بـ `Select`) |
| 🟩  | `MailKit`                                            | إرسال الإيميلات عبر SMTP                                               |
| 🟩  | `Serilog.AspNetCore`                                 | السجلات (Logging) في ملفات                                             |
| 🟩  | `QuestPDF`                                           | توليد الشهادة PDF على السيرفر                                          |
| 🟩  | `Swashbuckle.AspNetCore`                             | توثيق وتجربة الـ API (Swagger)                                         |

```csharp
// Program.cs (مختصر)
builder.Services.AddDbContext<AppDbContext>(o => o.UseSqlServer(cs));
builder.Services.AddAuthentication(JwtBearerDefaults.AuthenticationScheme).AddJwtBearer(/* + OnMessageReceived لـ SignalR */);
builder.Services.AddAuthorization(o => {
    o.AddPolicy("TeacherOnly", p => p.RequireRole("Teacher"));
    o.AddPolicy("StudentOnly", p => p.RequireRole("Student"));
});
builder.Services.AddSignalR();
builder.Services.AddSingleton<Channel<EmailJob>>(_ => Channel.CreateUnbounded<EmailJob>());
builder.Services.AddHostedService<EmailOutboxWorker>();
...
app.UseStaticFiles(/* كاش حسب StaticCachePolicy */);
app.UseAuthentication(); app.UseRateLimiter(); app.UseAuthorization();
app.MapControllers();
app.MapHub<AppHub>("/hubs/app");
app.MapFallback(SpaFallback.HandleAsync);   // index.html لمسارات Angular فقط (لا يلمس /api و/hubs و/uploads)
```

- 🟩 ضبط `Program.cs` (DI للطبقات، JWT + SignalR، Authorization Policies، Rate Limiting، Serilog، Swagger، `SpaFallback`).

## 5) الـ Enums

- 🟩 `UserRole` — Teacher = 1، Student = 2
- 🟩 `LessonType` — Video = 1، Pdf = 2، Text = 3
- 🟩 `QuestionType` — SingleChoice = 1، MultipleChoice = 2، TrueFalse = 3
- 🟩 `NoteStatus` — Pending = 1، Delivered = 2، Rejected = 3
- 🟩 `CertificateStatus` — Available = 1، Claimed = 2
- 🟩 `EmailStatus` — Pending = 0، Sent = 1، Failed = 2
- 🟩 `NotificationType` — StudentEnrolled = 1، ChatMessage = 2، NoteRequested = 3، NoteDelivered = 4، NoteRejected = 5، CertificateAvailable = 6، CertificateClaimed = 7، AccountCreated = 8، ReviewRequested = 9، ReviewSubmitted = 10

## 6) الـ Entities والجداول (21)

> الأعمدة والأنواع والقيود الكاملة. التواريخ `datetime2` UTC. السكريبت الكامل في ملحق الـ DDL.

### 6.1 المستخدمون والمصادقة

#### 🟩 Users

المدرس والطلاب في جدول واحد، يفرّق بينهم `Role`.

| العمود                  | النوع         | القيود               | ملاحظات                                                       |
| ----------------------- | ------------- | -------------------- | ------------------------------------------------------------- |
| Id                      | int           | PK, identity         |                                                               |
| FullName                | nvarchar(150) | NN                   | الاسم الكامل                                                  |
| UserName                | nvarchar(50)  | NN, UQ               | اسم الدخول، يحدده المدرس                                      |
| Email                   | nvarchar(256) | NN, Index            | لإرسال الإشعارات (غير فريد، قد يشترك طلاب في إيميل ولي الأمر) |
| PasswordHash            | nvarchar(500) | NN                   | ناتج `PasswordHasher` (PBKDF2)، لا تُخزَّن كلمة المرور نصًا   |
| Role                    | tinyint       | NN                   | 1 = Teacher، 2 = Student                                      |
| LevelId                 | int           | NULL, FK→Levels      | إجباري للطالب، فارغ للمدرس                                    |
| Phone                   | nvarchar(20)  | NULL                 |                                                               |
| AvatarUrl               | nvarchar(500) | NULL                 |                                                               |
| IsActive                | bit           | NN, default 1        | تعطيل الحساب يمنع الدخول                                      |
| MustChangePassword      | bit           | NN, default 1 للطلاب | يُجبر على تغييرها بعد أول دخول                                |
| CreatedByUserId         | int           | NULL, FK→Users       | المدرس الذي أنشأ الحساب                                       |
| CreatedAt / LastLoginAt | datetime2     | NN / NULL            |                                                               |
| IsDeleted               | bit           | NN, default 0        | Soft Delete                                                   |

#### 🟩 Levels

المستويات الدراسية التي يعرّفها المدرس.

| العمود    | النوع         | القيود        | ملاحظات             |
| --------- | ------------- | ------------- | ------------------- |
| Id        | int           | PK            |                     |
| Name      | nvarchar(100) | NN, UQ        | مثال: المستوى الأول |
| SortOrder | int           | NN            | ترتيب العرض         |
| IsActive  | bit           | NN, default 1 |                     |

#### 🟩 RefreshTokens

لتجديد الـ JWT وسحب الجلسات.

| العمود                | النوع         | القيود       | ملاحظات                            |
| --------------------- | ------------- | ------------ | ---------------------------------- |
| Id                    | int           | PK           |                                    |
| UserId                | int           | NN, FK→Users |                                    |
| TokenHash             | nvarchar(200) | NN, Index    | يُخزَّن الـ Hash لا الـ Token نفسه |
| CreatedAt / ExpiresAt | datetime2     | NN           |                                    |
| CreatedByIp           | nvarchar(45)  | NULL         |                                    |
| RevokedAt             | datetime2     | NULL         |                                    |
| ReplacedByTokenHash   | nvarchar(200) | NULL         | Rotation عند كل تجديد              |

### 6.2 الكورسات والمحتوى

#### 🟩 Courses

الكورس مرتبط بمستوى واحد.

| العمود                       | النوع         | القيود               | ملاحظات                                                                        |
| ---------------------------- | ------------- | -------------------- | ------------------------------------------------------------------------------ |
| Id                           | int           | PK                   |                                                                                |
| TeacherId                    | int           | NN, FK→Users         | يسهّل دعم أكثر من مدرس لاحقًا                                                  |
| LevelId                      | int           | NN, FK→Levels, Index | يحدد من يراه من الطلاب                                                         |
| Title                        | nvarchar(200) | NN                   |                                                                                |
| ShortDescription             | nvarchar(500) | NULL                 | تظهر في كارت Explore                                                           |
| Description                  | nvarchar(max) | NULL                 |                                                                                |
| ThumbnailUrl                 | nvarchar(500) | NULL                 |                                                                                |
| IsPublished                  | bit           | NN, default 0        | غير المنشور لا يظهر للطلاب                                                     |
| CertificateEnabled           | bit           | NN, default 1        | هل يمنح الكورس شهادة                                                           |
| AccessCode                   | nvarchar(12)  | NN, UQ               | كود الدخول: 8 أحرف عشوائية يولَّد تلقائيًا عند إنشاء الكورس، يُخزَّن بدون شرطة |
| AccessCodeUpdatedAt          | datetime2     | NN                   | وقت توليد/تجديد الكود                                                          |
| ReviewRequiredForCertificate | bit           | NN, default 0        | يشترط تقديم التقييم قبل استلام الشهادة                                         |
| SortOrder                    | int           | NN, default 0        |                                                                                |
| CreatedAt / UpdatedAt        | datetime2     | NN / NULL            |                                                                                |
| IsDeleted                    | bit           | NN, default 0        |                                                                                |

#### 🟩 Sections

أقسام الكورس.

| العمود    | النوع         | القيود                   | ملاحظات |
| --------- | ------------- | ------------------------ | ------- |
| Id        | int           | PK                       |         |
| CourseId  | int           | NN, FK→Courses (Cascade) |         |
| Title     | nvarchar(200) | NN                       |         |
| SortOrder | int           | NN                       |         |

#### 🟩 Lessons

دروس القسم.

| العمود          | النوع         | القيود                    | ملاحظات                      |
| --------------- | ------------- | ------------------------- | ---------------------------- |
| Id              | int           | PK                        |                              |
| SectionId       | int           | NN, FK→Sections (Cascade) |                              |
| Title           | nvarchar(200) | NN                        |                              |
| LessonType      | tinyint       | NN                        | 1 = Video، 2 = Pdf، 3 = Text |
| ContentUrl      | nvarchar(500) | NULL                      | رابط الفيديو أو مسار ملف PDF |
| TextContent     | nvarchar(max) | NULL                      | لدرس النص (HTML منظَّف)      |
| DurationSeconds | int           | NULL                      | مدة الفيديو                  |
| SortOrder       | int           | NN                        |                              |

### 6.3 الاختبارات

#### 🟩 Quizzes

الكويز يتبع كورسًا، وقد يتبع قسمًا بعينه.

| العمود                   | النوع           | القيود            | ملاحظات                            |
| ------------------------ | --------------- | ----------------- | ---------------------------------- |
| Id                       | int             | PK                |                                    |
| CourseId                 | int             | NN, FK→Courses    |                                    |
| SectionId                | int             | NULL, FK→Sections | فارغ = كويز عام للكورس             |
| Title                    | nvarchar(200)   | NN                |                                    |
| Description              | nvarchar(1000)  | NULL              |                                    |
| PassingPercent           | tinyint         | NN, default 60    | نسبة النجاح                        |
| TimeLimitMinutes         | int             | NULL              | فارغ = بدون وقت                    |
| MaxAttempts              | int             | NULL              | فارغ = غير محدود                   |
| ShuffleQuestions         | bit             | NN, default 0     |                                    |
| ShowCorrectAnswers       | bit             | NN, default 1     | إظهار الإجابات الصحيحة بعد التسليم |
| IsRequiredForCertificate | bit             | NN, default 1     | يُشترط النجاح فيه للشهادة          |
| IsPublished              | bit             | NN, default 0     |                                    |
| SortOrder / CreatedAt    | int / datetime2 | NN                |                                    |

#### 🟩 Questions

أسئلة الكويز.

| العمود       | النوع          | القيود                   | ملاحظات                                             |
| ------------ | -------------- | ------------------------ | --------------------------------------------------- |
| Id           | int            | PK                       |                                                     |
| QuizId       | int            | NN, FK→Quizzes (Cascade) |                                                     |
| Text         | nvarchar(2000) | NN                       |                                                     |
| QuestionType | tinyint        | NN                       | 1 = SingleChoice، 2 = MultipleChoice، 3 = TrueFalse |
| Points       | decimal(5,2)   | NN, default 1            |                                                     |
| ImageUrl     | nvarchar(500)  | NULL                     |                                                     |
| Explanation  | nvarchar(1000) | NULL                     | شرح الإجابة                                         |
| SortOrder    | int            | NN                       |                                                     |

#### 🟩 QuestionOptions

اختيارات السؤال.

| العمود     | النوع          | القيود                     | ملاحظات                     |
| ---------- | -------------- | -------------------------- | --------------------------- |
| Id         | int            | PK                         |                             |
| QuestionId | int            | NN, FK→Questions (Cascade) |                             |
| Text       | nvarchar(1000) | NN                         |                             |
| IsCorrect  | bit            | NN                         | لا يُرسل للطالب قبل التسليم |
| SortOrder  | int            | NN                         |                             |

#### 🟩 QuizAttempts

محاولات الطلاب.

| العمود                  | النوع        | القيود    | ملاحظات                         |
| ----------------------- | ------------ | --------- | ------------------------------- |
| Id                      | int          | PK        |                                 |
| QuizId / StudentId      | int          | NN, FK    | Index مركّب (QuizId, StudentId) |
| AttemptNumber           | int          | NN        |                                 |
| StartedAt / SubmittedAt | datetime2    | NN / NULL | الفارغ = لم تُسلَّم بعد         |
| Score / TotalPoints     | decimal(7,2) | NULL / NN |                                 |
| Percent                 | decimal(5,2) | NULL      |                                 |
| IsPassed                | bit          | NULL      |                                 |

#### 🟩 AttemptAnswers

صف لكل اختيار اختاره الطالب.

| العمود     | النوع | القيود                        | ملاحظات                              |
| ---------- | ----- | ----------------------------- | ------------------------------------ |
| Id         | int   | PK                            |                                      |
| AttemptId  | int   | NN, FK→QuizAttempts (Cascade) |                                      |
| QuestionId | int   | NN, FK→Questions              |                                      |
| OptionId   | int   | NN, FK→QuestionOptions        | UQ (AttemptId, QuestionId, OptionId) |

### 6.4 التسجيل والتقدّم والشهادات والتقييمات

#### 🟩 Enrollments

دخول الطالب إلى كورس.

| العمود          | النوع        | القيود         | ملاحظات                        |
| --------------- | ------------ | -------------- | ------------------------------ |
| Id              | int          | PK             |                                |
| StudentId       | int          | NN, FK→Users   |                                |
| CourseId        | int          | NN, FK→Courses | UQ (StudentId, CourseId)       |
| EnrolledAt      | datetime2    | NN             |                                |
| ProgressPercent | decimal(5,2) | NN, default 0  | يُحسب من الدروس المكتملة       |
| LastAccessedAt  | datetime2    | NULL           |                                |
| CompletedAt     | datetime2    | NULL           | يُملأ عند استيفاء شروط الإنهاء |

#### 🟩 LessonProgress

تقدّم الطالب في كل درس.

| العمود              | النوع     | القيود                       | ملاحظات                      |
| ------------------- | --------- | ---------------------------- | ---------------------------- |
| Id                  | int       | PK                           |                              |
| EnrollmentId        | int       | NN, FK→Enrollments (Cascade) |                              |
| LessonId            | int       | NN, FK→Lessons               | UQ (EnrollmentId, LessonId)  |
| IsCompleted         | bit       | NN, default 0                |                              |
| CompletedAt         | datetime2 | NULL                         |                              |
| LastPositionSeconds | int       | NN, default 0                | لاستكمال الفيديو من حيث توقف |

#### 🟩 Certificates

شهادة واحدة لكل تسجيل.

| العمود               | النوع        | القيود     | ملاحظات                                   |
| -------------------- | ------------ | ---------- | ----------------------------------------- |
| Id                   | int          | PK         |                                           |
| EnrollmentId         | int          | NN, FK, UQ |                                           |
| StudentId / CourseId | int          | NN, FK     | مكرّرة لتسريع استعلامات المدرس            |
| CertificateNumber    | nvarchar(30) | NN, UQ     | رمز عشوائي للتحقق العام                   |
| Status               | tinyint      | NN         | 1 = Available، 2 = Claimed                |
| IssuedAt             | datetime2    | NN         | وقت إتاحتها للطالب                        |
| ClaimedAt            | datetime2    | NULL       | وقت استلام الطالب لها، وهو ما يراه المدرس |

#### 🟩 CourseReviews

تقييم الطالب للكورس بعد إنهائه (تقييم واحد لكل تسجيل).

| العمود                | النوع          | القيود                 | ملاحظات                                 |
| --------------------- | -------------- | ---------------------- | --------------------------------------- |
| Id                    | int            | PK                     |                                         |
| EnrollmentId          | int            | NN, FK→Enrollments, UQ | يضمن تقييمًا واحدًا لكل طالب في كل كورس |
| CourseId / StudentId  | int            | NN, FK                 | مكرّرة لتسريع الإحصائيات                |
| Rating                | tinyint        | NN                     | التقييم العام من 1 إلى 5                |
| ContentRating         | tinyint        | NULL                   | تقييم المحتوى 1–5                       |
| ExplanationRating     | tinyint        | NULL                   | تقييم الشرح 1–5                         |
| LikedText             | nvarchar(2000) | NULL                   | ما أعجبه                                |
| ImproveText           | nvarchar(2000) | NULL                   | ما يحتاج تحسينًا                        |
| WouldRecommend        | bit            | NULL                   | هل يوصي بالكورس                         |
| IsAnonymous           | bit            | NN, default 0          | لو 1 يُخفى اسم الطالب عن المدرس         |
| CreatedAt / UpdatedAt | datetime2      | NN / NULL              |                                         |
| TeacherSeenAt         | datetime2      | NULL                   | وقت اطلاع المدرس (الفارغ = جديد)        |

### 6.5 المذكرات

#### 🟩 NoteRequests

طلبات المذكرات.

| العمود                    | النوع          | القيود         | ملاحظات                                  |
| ------------------------- | -------------- | -------------- | ---------------------------------------- |
| Id                        | int            | PK             |                                          |
| StudentId                 | int            | NN, FK→Users   |                                          |
| CourseId                  | int            | NN, FK→Courses | يجب أن يكون الطالب مسجلًا فيه            |
| Message                   | nvarchar(1000) | NULL           | ملاحظة الطالب                            |
| Status                    | tinyint        | NN, default 1  | 1 = Pending، 2 = Delivered، 3 = Rejected |
| RequestedAt / ProcessedAt | datetime2      | NN / NULL      |                                          |
| TeacherReply              | nvarchar(1000) | NULL           | رسالة المدرس عند التسليم أو الرفض        |
| ProcessedByUserId         | int            | NULL, FK→Users |                                          |

#### 🟩 NoteRequestFiles

الملفات التي يرفعها المدرس عند التسليم.

| العمود                  | النوع                  | القيود           | ملاحظات             |
| ----------------------- | ---------------------- | ---------------- | ------------------- |
| Id                      | int                    | PK               |                     |
| NoteRequestId           | int                    | NN, FK (Cascade) |                     |
| FileName / FilePath     | nvarchar(260 / 500)    | NN               | المسار خارج wwwroot |
| ContentType / SizeBytes | nvarchar(100) / bigint | NN               |                     |
| UploadedAt              | datetime2              | NN               |                     |

### 6.6 الشات والإشعارات والإيميل

#### 🟩 Conversations

محادثة واحدة لكل (مدرس، طالب).

| العمود                                  | النوع         | القيود        | ملاحظات                   |
| --------------------------------------- | ------------- | ------------- | ------------------------- |
| Id                                      | int           | PK            |                           |
| TeacherId / StudentId                   | int           | NN, FK→Users  | UQ (TeacherId, StudentId) |
| CreatedAt                               | datetime2     | NN            |                           |
| LastMessageAt                           | datetime2     | NULL          | لترتيب القائمة            |
| LastMessagePreview                      | nvarchar(200) | NULL          |                           |
| TeacherUnreadCount / StudentUnreadCount | int           | NN, default 0 | عدّادات غير المقروء       |

#### 🟩 ChatMessages

الرسائل.

| العمود                         | النوع               | القيود              | ملاحظات                             |
| ------------------------------ | ------------------- | ------------------- | ----------------------------------- |
| Id                             | bigint              | PK                  |                                     |
| ConversationId                 | int                 | NN, FK (Cascade)    | Index (ConversationId, SentAt DESC) |
| SenderId                       | int                 | NN, FK→Users        |                                     |
| Content                        | nvarchar(4000)      | NN                  |                                     |
| AttachmentUrl / AttachmentName | nvarchar(500 / 260) | NULL                |                                     |
| IsRead / ReadAt                | bit / datetime2     | NN default 0 / NULL |                                     |
| SentAt                         | datetime2           | NN                  |                                     |

#### 🟩 Notifications

إشعارات الموقع (ويدفعها SignalR لحظيًا).

| العمود                              | النوع               | القيود              | ملاحظات                                |
| ----------------------------------- | ------------------- | ------------------- | -------------------------------------- |
| Id                                  | bigint              | PK                  |                                        |
| UserId                              | int                 | NN, FK→Users        | Index (UserId, IsRead, CreatedAt DESC) |
| Type                                | tinyint             | NN                  | انظر جدول الـ Enums                    |
| Title / Body                        | nvarchar(200 / 500) | NN                  |                                        |
| RelatedEntityType / RelatedEntityId | nvarchar(50) / int  | NULL                | مثال: Course / 12                      |
| ActionUrl                           | nvarchar(300)       | NULL                | مسار صفحة Angular عند الضغط            |
| IsRead / ReadAt                     | bit / datetime2     | NN default 0 / NULL |                                        |
| CreatedAt                           | datetime2           | NN                  |                                        |

#### 🟩 EmailOutbox

طابور الإيميلات (Outbox) حتى لا تضيع عند إعادة تشغيل التطبيق.

| العمود                             | النوع          | القيود           | ملاحظات                           |
| ---------------------------------- | -------------- | ---------------- | --------------------------------- |
| Id                                 | bigint         | PK               |                                   |
| ToEmail                            | nvarchar(256)  | NN               |                                   |
| Subject                            | nvarchar(300)  | NN               |                                   |
| BodyHtml                           | nvarchar(max)  | NN               |                                   |
| AttachmentPaths                    | nvarchar(max)  | NULL             | JSON لمسارات الملفات المرفقة      |
| Status                             | tinyint        | NN, default 0    | 0 = Pending، 1 = Sent، 2 = Failed |
| Attempts                           | int            | NN, default 0    | حد أقصى 5 محاولات                 |
| LastError                          | nvarchar(1000) | NULL             |                                   |
| CreatedAt / NextAttemptAt / SentAt | datetime2      | NN / NULL / NULL |                                   |

### 6.7 العلاقات

|     | من                  | إلى                           | النوع        | عند الحذف |
| --- | ------------------- | ----------------------------- | ------------ | --------- |
| 🟩  | Levels              | Users (الطلاب)                | واحد لمتعدد  | Restrict  |
| 🟩  | Levels              | Courses                       | واحد لمتعدد  | Restrict  |
| 🟩  | Users (المدرس)      | Courses                       | واحد لمتعدد  | Restrict  |
| 🟩  | Courses             | Sections                      | واحد لمتعدد  | Cascade   |
| 🟩  | Sections            | Lessons                       | واحد لمتعدد  | Cascade   |
| 🟩  | Courses             | Quizzes                       | واحد لمتعدد  | Cascade   |
| 🟩  | Quizzes             | Questions                     | واحد لمتعدد  | Cascade   |
| 🟩  | Questions           | QuestionOptions               | واحد لمتعدد  | Cascade   |
| 🟩  | Quizzes / Users     | QuizAttempts                  | واحد لمتعدد  | Restrict  |
| 🟩  | QuizAttempts        | AttemptAnswers                | واحد لمتعدد  | Cascade   |
| 🟩  | Users + Courses     | Enrollments                   | متعدد لمتعدد | Restrict  |
| 🟩  | Enrollments         | LessonProgress                | واحد لمتعدد  | Cascade   |
| 🟩  | Enrollments         | Certificates                  | واحد لواحد   | Restrict  |
| 🟩  | Enrollments         | CourseReviews                 | واحد لواحد   | Restrict  |
| 🟩  | Users + Courses     | NoteRequests                  | متعدد لمتعدد | Restrict  |
| 🟩  | NoteRequests        | NoteRequestFiles              | واحد لمتعدد  | Cascade   |
| 🟩  | Users (مدرس + طالب) | Conversations                 | زوج فريد     | Restrict  |
| 🟩  | Conversations       | ChatMessages                  | واحد لمتعدد  | Cascade   |
| 🟩  | Users               | Notifications / RefreshTokens | واحد لمتعدد  | Cascade   |

### 6.8 الفهارس المهمة

- 🟩 `Users(UserName)` فريد، `Users(Role, LevelId)` لقوائم الطلاب.
- 🟩 `Courses(LevelId, IsPublished)` لصفحة Explore، و`Courses(AccessCode)` فريد.
- 🟩 `CourseReviews(CourseId, CreatedAt DESC)` و`CourseReviews(EnrollmentId)` فريد.
- 🟩 `Enrollments(StudentId, CourseId)` فريد، و`Enrollments(CourseId)`.
- 🟩 `ChatMessages(ConversationId, SentAt DESC)` للتحميل بالصفحات.
- 🟩 `Notifications(UserId, IsRead, CreatedAt DESC)`.
- 🟩 `EmailOutbox(Status, NextAttemptAt)` لعمل الـ Worker.

### 6.9 `AppDbContext` والـ Configurations

- 🟩 تسجيل الـ 21 `DbSet` وتطبيق الـ Configurations عبر `ApplyConfigurationsFromAssembly`.
- 🟩 Global Query Filter: `Users.IsDeleted == false` و`Courses.IsDeleted == false`.
- 🟩 تحويل الـ Enums إلى `tinyint` (`HasConversion<byte>()`).
- 🟩 كل العلاقات المتعددة المسارات `OnDelete(DeleteBehavior.Restrict)` (انظر ملحق الـ DDL للقرارات).
- 🟩 العلاقات `Cascade`: Sections←Courses، Lessons←Sections، Quizzes←Courses، Questions←Quizzes، QuestionOptions←Questions، AttemptAnswers←QuizAttempts، LessonProgress←Enrollments و Lessons، NoteRequestFiles←NoteRequests، ChatMessages←Conversations، Notifications و RefreshTokens←Users.
- 🟩 الفهارس والقيود الفريدة والـ Check Constraints كما في ملحق الـ DDL (منها `UX_NoteRequests_OnePending` فهرس مفلتر).
- 🟩 حقول `decimal` بدقة محددة (`Points` 5,2 / `Score` 7,2 / `Percent` 5,2).
- 🟩 تعيين `CreatedAt` تلقائيًا من `IDateTimeProvider` في `SaveChangesAsync`.

## 7) الواجهات والخدمات (Interfaces & Services)

#### 🟩 `IAppDbContext` — Application/Interfaces

- 🟩 `DbSet<T>` لكل الـ 21 Entity
- 🟩 `SaveChangesAsync(ct)`
- 🟩 `BeginTransactionAsync(ct)` _(غير مطلوب بالتصميم: كل عملية حساسة (الانضمام، تسليم الكويز، استلام الشهادة) هي `SaveChanges` واحدة ذرّية، مع فهارس فريدة تمنع التكرار وسلوك Idempotent)_

#### 🟩 `ICurrentUser` — API/Services

- 🟩 `UserId` و`Role` و`IsAuthenticated` من الـ JWT Claims
- 🟩 `IsTeacher` / `IsStudent`

#### 🟩 `IDateTimeProvider` — Infrastructure

- 🟩 `UtcNow` (لتسهيل الاختبارات)

#### 🟩 `ITokenService` — Infrastructure

- 🟩 `CreateAccessToken(User)`
- 🟩 `GenerateRefreshToken()`
- 🟩 `Hash(token)`

#### 🟩 `IAuthService` — Application

- 🟩 `LoginAsync(LoginRequest, ip)` (يفحص التعطيل والقفل المؤقت ويحدّث `LastLoginAt`)
- 🟩 `RefreshAsync(refreshToken, ip)` (Rotation)
- 🟩 `LogoutAsync(refreshToken)`
- 🟩 `GetMeAsync()`
- 🟩 `ChangePasswordAsync(request)` (يصفّر `MustChangePassword` ويسحب باقي الجلسات)

#### 🟩 `ILevelService` — Application

- 🟩 `GetAllAsync()`
- 🟩 `CreateAsync(request)`
- 🟩 `UpdateAsync(id, request)`
- 🟩 `DeleteAsync(id)` (يرمي `LEVEL_IN_USE`)

#### 🟩 `IStudentService` — Application

- 🟩 `SearchAsync(StudentFilter)`
- 🟩 `CreateAsync(request)` (يفحص `USERNAME_TAKEN` ويرسل ترحيب اختياري بالإيميل)
- 🟩 `GetDetailsAsync(id)` (كورسات + تقدّم + نتائج + شهادات)
- 🟩 `UpdateAsync(id, request)`
- 🟩 `ChangeLevelAsync(id, levelId)`
- 🟩 `SetStatusAsync(id, isActive)` (يسحب الـ Refresh Tokens عند التعطيل)
- 🟩 `ResetPasswordAsync(id, newPassword)`
- 🟩 `SoftDeleteAsync(id)`

#### 🟩 `ICourseService` — Application

- 🟩 `SearchAsync(CourseFilter)`
- 🟩 `CreateAsync(request)` (يولّد `AccessCode`)
- 🟩 `GetAsync(id)`
- 🟩 `UpdateAsync(id, request)`
- 🟩 `DeleteAsync(id)` (Soft)
- 🟩 `SetThumbnailAsync(id, file)`
- 🟩 `PublishAsync(id)` (يتطلب درسًا واحدًا على الأقل)
- 🟩 `UnpublishAsync(id)`
- 🟩 `UpdateSettingsAsync(id, request)`
- 🟩 `GetStudentsAsync(id)`

#### 🟩 `ICourseAccessService` — Application

- 🟩 `GenerateUniqueCodeAsync()` (8 أحرف، `RandomNumberGenerator`)
- 🟩 `Normalize(code)` (trim + upper + إزالة `-` والمسافات)
- 🟩 `RegenerateAsync(courseId)`
- 🟩 `JoinAsync(studentId, courseId?, code)` (الكورس منشور ← مستوى الطالب ← الكود ← ينشئ Enrollment ← إشعار المدرس)
- 🟩 تتبّع المحاولات الخاطئة: 5 خلال 10 دقائق ← قفل (`IMemoryCache`)

#### 🟩 `ISectionService` — Application

- 🟩 `CreateAsync(courseId, request)`
- 🟩 `UpdateAsync(id, request)`
- 🟩 `DeleteAsync(id)` (يصفّر `Quizzes.SectionId` أولًا)
- 🟩 `ReorderAsync(courseId, items)`

#### 🟩 `ILessonService` — Application

- 🟩 `CreateAsync(sectionId, request)`
- 🟩 `UpdateAsync(id, request)`
- 🟩 `DeleteAsync(id)` (يحذف الملف ويعيد حساب التقدّم؛ مغطّى باختبار تكامل)
- 🟩 `ReorderAsync(sectionId, items)`
- 🟩 `UploadFileAsync(id, file)`
- 🟩 `GetFileAsync(id, forStudent)` (يتحقق من التسجيل)

#### 🟩 `IEnrollmentService` — Application

- 🟩 `ExploreAsync(studentId, search, page)` (مستوى الطالب + منشور فقط، بدون الكود)
- 🟩 `GetCourseDetailsAsync(studentId, courseId)` (`LEVEL_MISMATCH`)
- 🟩 `GetMyCoursesAsync(studentId)`
- 🟩 `GetLearnAsync(studentId, courseId)` (`NOT_ENROLLED`)
- 🟩 `GetHomeAsync(studentId)`

#### 🟩 `IProgressService` — Application

- 🟩 `CompleteLessonAsync(studentId, lessonId)`
- 🟩 `SavePositionAsync(studentId, lessonId, seconds)`
- 🟩 `RecalculateAsync(enrollmentId)`
- 🟩 `EvaluateCompletionAsync(enrollmentId)` (100% دروس + نجاح الكويزات المطلوبة ← `CompletedAt` + إنشاء الشهادة + إشعار طلب التقييم)

#### 🟩 `IQuizService` — Application

- 🟩 `CreateAsync(courseId, request)`
- 🟩 `GetAsync(id)`
- 🟩 `UpdateAsync(id, request)`
- 🟩 `DeleteAsync(id)` (`QUIZ_HAS_ATTEMPTS`)
- 🟩 `PublishAsync(id)` (سؤال واحد على الأقل + إجابة صحيحة لكل سؤال) و`UnpublishAsync(id)`
- 🟩 `AddQuestionAsync(quizId, request)`
- 🟩 `UpdateQuestionAsync(id, request)`
- 🟩 `DeleteQuestionAsync(id)`
- 🟩 `ReorderQuestionsAsync(quizId, items)`
- 🟩 `GetAttemptsAsync(quizId)` + الملخص

#### 🟩 `IQuizAttemptService` — Application

- 🟩 `GetForStudentAsync(studentId, quizId)` (بدون `isCorrect`)
- 🟩 `StartAsync(studentId, quizId)` (`ATTEMPTS_EXCEEDED`)
- 🟩 `SubmitAsync(studentId, attemptId, answers)` (تصحيح + مهلة 30 ثانية بعد الانتهاء + `EvaluateCompletionAsync`)
- 🟩 `GetResultAsync(studentId, attemptId)`

#### 🟩 `IReviewService` — Application

- 🟩 `GetMineAsync(studentId, courseId)` + `canReview`
- 🟩 `CreateAsync(studentId, courseId, request)` (`REVIEW_NOT_ALLOWED` / `REVIEW_ALREADY_EXISTS` + إشعار وإيميل للمدرس)
- 🟩 `UpdateAsync(studentId, courseId, request)`
- 🟩 `GetPendingAsync(studentId)`
- 🟩 `SearchAsync(ReviewFilter)` (المجهول بدون بيانات الطالب)
- 🟩 `GetSummaryAsync(courseId?, from?, to?)`
- 🟩 `MarkSeenAsync(id)` / `MarkAllSeenAsync(courseId?)`

#### 🟩 `ICertificateService` — Application

- 🟩 `IssueIfEligibleAsync(enrollmentId)`
- 🟩 `GetMineAsync(studentId)`
- 🟩 `ClaimAsync(studentId, id)` (`REVIEW_REQUIRED` + إشعار وإيميل للمدرس)
- 🟩 `DownloadPdfAsync(studentId, id)`
- 🟩 `SearchForTeacherAsync(CertificateFilter)`
- 🟩 `VerifyAsync(number)` (عام)

#### 🟩 `ICertificatePdfGenerator` — Infrastructure

- 🟩 `Generate(CertificateData)` ← `byte[]` (QuestPDF + خط Cairo + QR)

#### 🟩 `INoteService` — Application

- 🟩 `RequestAsync(studentId, request)` (`NOT_ENROLLED` / `NOTE_ALREADY_PENDING`)
- 🟩 `GetMineAsync(studentId)`
- 🟩 `GetFileAsync(studentId, fileId)`
- 🟩 `SearchAsync(NoteFilter)`
- 🟩 `GetAsync(id)`
- 🟩 `DeliverAsync(id, files, reply)` (حفظ الملفات + إشعار + إيميل بالمرفقات) _(عليه اختبارات وحدة وتكامل؛ يبقى تجربة إرسال المرفق بالإيميل يدويًا)_
- 🟩 `RejectAsync(id, reply)`

#### 🟩 `IChatService` — Application

- 🟩 `GetConversationsAsync()` (المدرس)
- 🟩 `StartWithAsync(studentId)`
- 🟩 `GetMyConversationAsync()` (الطالب)
- 🟩 `GetMessagesAsync(conversationId, beforeId, take)`
- 🟩 `SendAsync(conversationId, content, attachment?)` (حفظ + عدّادات + Push + إشعار + إيميل بـ Throttling) _(الـ Throttling مُنجز: يُرسل إيميل لو المستقبِل غير متصل وخلال آخر 10 دقائق لم يُرسل إيميل لنفس المحادثة)_
- 🟩 `MarkReadAsync(conversationId)`
- 🟩 `GetUnreadCountAsync()`
- 🟩 `SaveAttachmentAsync(...)` / `GetAttachmentAsync(messageId)`

#### 🟩 `INotificationService` — Application

- 🟩 `NotifyAsync(userId, type, title, body, entityType?, entityId?, actionUrl?, sendEmail, template?)` (يحفظ + Push + يضيف الإيميل للطابور)
- 🟩 `ListAsync(unreadOnly, page)`
- 🟩 `GetUnreadCountAsync()`
- 🟩 `MarkReadAsync(id)` / `MarkAllReadAsync()`
- 🟩 `DeleteAsync(id)`

#### 🟩 `IRealtimeNotifier` — API (SignalRRealtimeNotifier)

- 🟩 `PushNotificationAsync(userId, dto)`
- 🟩 `PushMessageAsync(userId, dto)`
- 🟩 `PushMessagesReadAsync(userId, conversationId)`
- 🟩 `PushUnreadCountAsync(userId, counts)`
- 🟩 `PushPresenceAsync(userIds, userId, isOnline)`

#### 🟩 `IPresenceTracker` — API

- 🟩 `UserConnected` / `UserDisconnected` (عدّاد اتصالات لكل مستخدم)
- 🟩 `IsOnline(userId)`

#### 🟩 `IEmailSender` — Infrastructure

- 🟩 `SendAsync(EmailMessage)` عبر MailKit (STARTTLS 587)

#### 🟩 `IEmailQueue` — Infrastructure

- 🟩 `EnqueueAsync(to, subject, bodyHtml, attachmentPaths?)` (صف `EmailOutbox` + إشارة في `Channel<EmailJob>`)

#### 🟩 `IEmailTemplateRenderer` — Infrastructure

- 🟩 `Render(template, model, lang)` ← HTML + نسخة نصية

#### 🟩 `IFileStorage` — Infrastructure

- 🟩 `SaveAsync(stream, kind, originalName)` (يتحقق من الامتداد والحجم و Magic Bytes، اسم GUID)
- 🟩 `OpenReadAsync(path)`
- 🟩 `DeleteAsync(path)`

#### 🟩 `IDashboardService` — Application

- 🟩 `GetTeacherDashboardAsync()`

#### 🟩 `IProfileService` — Application

- 🟩 `GetAsync()`
- 🟩 `UpdateAsync(request)`
- 🟩 `SetAvatarAsync(file)`

## 8) قواعد العمل (Business Rules)

### الحسابات والمستويات

- 🟩 لا يوجد Endpoint للتسجيل الذاتي. حسابات الطلاب يُنشئها المدرس فقط.
- 🟩 الطالب لا يُنشأ بدون `LevelId` و`Email` واسم مستخدم فريد.
- 🟩 الحساب المعطّل (`IsActive = false`) لا يستطيع تسجيل الدخول وتُسحب Refresh Tokens الخاصة به.
- 🟩 عند تغيير مستوى طالب: يرى كورسات المستوى الجديد في Explore، وتبقى كورساته المسجَّل فيها متاحة في My Courses. _(مغطّى باختبار تكامل)_
- 🟩 لا يُحذف مستوى مرتبط بطلاب أو كورسات (يُعطَّل بدلًا من ذلك).

### الكورسات والتسجيل

- 🟩 الكورس غير المنشور لا يظهر للطلاب مطلقًا، ولا يمكن التسجيل فيه.
- 🟩 الطالب يرى ويسجّل فقط في الكورسات المنشورة التي يطابق `LevelId` الخاص بها مستواه. الفحص يتم **في السيرفر** وليس في الواجهة فقط.
- 🟩 التسجيل مرة واحدة لكل (طالب، كورس)؛ التكرار يعيد التسجيل القائم.
- 🟩 عند الانضمام بالكود ينشأ إشعار للمدرس (موقع + إيميل).
- 🟩 تعديل كورس منشور مسموح، وعند حذف درس تُعاد حسابات نسب التقدّم. _(مغطّى باختبار تكامل. إضافة درس جديد لا تعيد الحساب فورًا؛ تتحدث عند أول إكمال تالٍ.)_

### كود دخول الكورس

- 🟩 عند إنشاء أي كورس يُولَّد له كود من **8 أحرف** عشوائية (أحرف كبيرة وأرقام بدون الرموز الملتبسة `0 O 1 I`) باستخدام `RandomNumberGenerator`، ويُتحقَّق من عدم تكراره. يُعرض بصيغة `XXXX-XXXX`.
- 🟩 الكود **واحد لكل كورس** (وليس لكل طالب)، يسلّمه المدرس للطلاب (مباشرة أو عبر الشات). يراه المدرس فقط، ولا يظهر في أي رد للطالب.
- 🟩 الطالب يكتب الكود **مرة واحدة فقط**؛ عند صحته ينشأ `Enrollment` ويُفتح له الكورس دائمًا بدون كود بعدها.
- 🟩 تُنظَّف المدخلات (إزالة المسافات والشرطة وتحويل لأحرف كبيرة) قبل المقارنة.
- 🟩 الفحوصات بالترتيب: الكورس موجود ← منشور ← من مستوى الطالب (`LEVEL_MISMATCH`) ← الكود صحيح (`INVALID_ACCESS_CODE`). المدرس لا يمكنه الانضمام كطالب.
- 🟩 لو الطالب مسجَّل بالفعل يُعاد التسجيل القائم (`alreadyEnrolled = true`) دون إشعار مكرر.
- 🟩 **تجديد الكود** من المدرس يُبطل الكود القديم للمنضمين الجدد فقط، والطلاب المسجَّلون لا يتأثرون.
- 🟩 حماية من التخمين: 5 محاولات خاطئة خلال 10 دقائق لنفس الطالب ← قفل 10 دقائق (`ACCESS_CODE_LOCKED`) + `Rate Limiting` على مسارات الانضمام، وتُسجَّل المحاولات الفاشلة.

### التقييمات

- 🟩 يحق للطالب تقييم الكورس فقط بعد **إنهائه** (`CompletedAt` غير فارغ)، وإلا `REVIEW_NOT_ALLOWED`.
- 🟩 تقييم **واحد** لكل (طالب، كورس)، ويمكن تعديله لاحقًا (`UpdatedAt`).
- 🟩 عند إنهاء الكورس: يصل الطالب إشعار (+ إيميل) بطلب التقييم، ويظهر له نموذج التقييم في المشغّل وأيقونة "قيّم الكورس" في كورساتي. التقييم **اختياري** افتراضيًا ولا يتكرر التذكير.
- 🟩 لو فعّل المدرس `ReviewRequiredForCertificate` على الكورس لا يستلم الطالب الشهادة قبل التقييم (`REVIEW_REQUIRED`).
- 🟩 التقييم **المجهول**: لا يُرجع السيرفر اسم الطالب ولا معرّفه للمدرس إطلاقًا.
- 🟩 عند إرسال تقييم يصل المدرس إشعار (موقع + إيميل) ويُعدّ تقييمًا "جديدًا" حتى يطّلع عليه (`TeacherSeenAt`).
- 🟩 إحصائيات المدرس (المتوسط، التوزيع، نسبة التوصية، الاتجاه الشهري) تُحسب في السيرفر ويمكن تصفيتها بالكورس والفترة.

### التقدّم والإنهاء والشهادة

- 🟩 `ProgressPercent = الدروس المكتملة ÷ إجمالي الدروس × 100`.
- 🟩 يُعتبر الكورس **منتهيًا** عندما: يكتمل 100% من الدروس **و**ينجح الطالب في كل كويز مفعّل فيه `IsRequiredForCertificate`.
- 🟩 عند الإنهاء يُملأ `CompletedAt` وتُنشأ شهادة بحالة `Available` وتظهر للطالب مع إشعار.
- 🟩 عندما يضغط الطالب **استلام الشهادة** تصبح `Claimed` ويُسجَّل `ClaimedAt` ويصل المدرس إشعار، وتظهر في صفحة شهادات المدرس.
- 🟩 إن كان `ReviewRequiredForCertificate` مفعّلًا يُشترط أن يكون الطالب قد قدّم تقييمه قبل الاستلام.
- 🟩 الشهادة تُولَّد PDF باسم الطالب والكورس والتاريخ ورقم الشهادة، ويمكن التحقق منها برقمها.

### الاختبارات

- 🟩 إجابات الاختيارات الصحيحة **لا تُرسل** للطالب قبل التسليم.
- 🟩 الدرجة تُحسب في السيرفر. السؤال متعدد الإجابات يُعطى درجته كاملة فقط عند اختيار كل الصحيح وعدم اختيار خطأ.
- 🟩 لا تزيد المحاولات على `MaxAttempts`، والمحاولة التي تجاوزت `TimeLimitMinutes` تُقفل بعد مهلة 30 ثانية (الواجهة تسلّم تلقائيًا عند `endsAt`).
- 🟩 تُحتسب أعلى نتيجة للطالب عند فحص شرط النجاح.

### المذكرات

- 🟩 الطالب يطلب مذكرة لكورس **مسجَّل فيه فقط**.
- 🟩 لا يُسمح بطلب جديد لنفس الكورس ما دام هناك طلب `Pending`.
- 🟩 عند التسليم يرفع المدرس ملفًا أو أكثر (PDF غالبًا) مع رد اختياري، فتصل للطالب إشعارًا وإيميلًا بالمرفقات ورابط تحميل داخل الموقع. _(إيميل المرفق لم يُجرَّب يدويًا بعد)_

### الشات

- 🟩 الطالب يتحدث مع المدرس فقط، ولا يوجد شات بين الطلاب.
- 🟩 عند أول رسالة تُنشأ `Conversation` تلقائيًا.
- 🟩 تُعتبر الرسائل مقروءة عندما يفتح الطرف الآخر المحادثة، وتصفَّر عدّاداته.
- 🟩 لتفادي إغراق الإيميل: إيميل الرسالة يُرسل إذا كان المستقبِل غير متصل ولم يُرسَل إيميل لنفس المحادثة خلال آخر 10 دقائق (الفترة قابلة للضبط).

## 9) الـ Endpoints (REST)

> كل المسارات تحت `/api` (ما عدا `/health` و`/hubs/app`). كل ما عدا الدخول والتحقق من الشهادة يحتاج `Authorization: Bearer <token>`. كل مسار فيه `{id}` يتحقق من **ملكية المورد** وليس الدور فقط.
> المصدر الملزِم لأشكال الطلبات والردود: `docs/swagger.json`. إجمالي المسارات: **102** (الـ 101 الموثّقة + `PATCH /api/quizzes/{id}/unpublish`).

### 9.1 المصادقة Auth

|     | Method | Route                       | الصلاحية  | الوصف / الحقول                                                                                                             |
| --- | ------ | --------------------------- | --------- | -------------------------------------------------------------------------------------------------------------------------- |
| 🟩  | `POST` | `/api/auth/login`           | عام       | body: `userName, password` ← `accessToken, refreshToken, expiresAt, user{id, fullName, role, levelId, mustChangePassword}` |
| 🟩  | `POST` | `/api/auth/refresh`         | عام       | body: `refreshToken` ← توكن جديد (Rotation)                                                                                |
| 🟩  | `POST` | `/api/auth/logout`          | أي مستخدم | سحب الـ Refresh Token الحالي                                                                                               |
| 🟩  | `GET`  | `/api/auth/me`              | أي مستخدم | بيانات المستخدم الحالي                                                                                                     |
| 🟩  | `POST` | `/api/auth/change-password` | أي مستخدم | body: `currentPassword, newPassword` وتُصفّر `MustChangePassword` وترجع `LoginResponse` جديد                               |

### 9.2 المستويات Levels

|     | Method   | Route              | الصلاحية  | الوصف / الحقول                                    |
| --- | -------- | ------------------ | --------- | ------------------------------------------------- |
| 🟩  | `GET`    | `/api/levels`      | أي مستخدم | قائمة المستويات النشطة (`includeInactive` للمدرس) |
| 🟩  | `POST`   | `/api/levels`      | المدرس    | body: `name, sortOrder`                           |
| 🟩  | `PUT`    | `/api/levels/{id}` | المدرس    | تعديل الاسم أو الترتيب أو التفعيل                 |
| 🟩  | `DELETE` | `/api/levels/{id}` | المدرس    | يُرفض إن كان مرتبطًا بطلاب أو كورسات              |

### 9.3 إدارة الطلاب Students

|     | Method   | Route                               | الصلاحية | الوصف / الحقول                                                                 |
| --- | -------- | ----------------------------------- | -------- | ------------------------------------------------------------------------------ |
| 🟩  | `GET`    | `/api/students`                     | المدرس   | query: `search, levelId, isActive, page, pageSize` ← قائمة بالصفحات            |
| 🟩  | `POST`   | `/api/students`                     | المدرس   | body: `fullName, userName, email, phone?, password, levelId, sendWelcomeEmail` |
| 🟩  | `GET`    | `/api/students/{id}`                | المدرس   | بيانات الطالب + كورساته وتقدّمه + نتائج الاختبارات + شهاداته                   |
| 🟩  | `PUT`    | `/api/students/{id}`                | المدرس   | تعديل الاسم والإيميل والهاتف                                                   |
| 🟩  | `PATCH`  | `/api/students/{id}/level`          | المدرس   | body: `levelId`                                                                |
| 🟩  | `PATCH`  | `/api/students/{id}/status`         | المدرس   | body: `isActive` (تعطيل/تفعيل)                                                 |
| 🟩  | `POST`   | `/api/students/{id}/reset-password` | المدرس   | body: `newPassword` وتُفعّل `MustChangePassword`                               |
| 🟩  | `DELETE` | `/api/students/{id}`                | المدرس   | Soft Delete                                                                    |

### 9.4 الكورسات (المدرس) Courses

|     | Method   | Route                                      | الصلاحية | الوصف / الحقول                                                                                                                |
| --- | -------- | ------------------------------------------ | -------- | ----------------------------------------------------------------------------------------------------------------------------- |
| 🟩  | `GET`    | `/api/courses`                             | المدرس   | query: `levelId, isPublished, search, page` ← كارت: عنوان، مستوى، عدد الدروس، عدد الطلاب، الحالة، متوسط التقييم، `accessCode` |
| 🟩  | `POST`   | `/api/courses`                             | المدرس   | body: `title, levelId, shortDescription, description, certificateEnabled`                                                     |
| 🟩  | `GET`    | `/api/courses/{id}`                        | المدرس   | الكورس كاملًا بأقسامه ودروسه وكويزاته + `accessCode` و`accessCodeUpdatedAt` و`reviewRequiredForCertificate`                   |
| 🟩  | `PUT`    | `/api/courses/{id}`                        | المدرس   | تعديل البيانات الأساسية                                                                                                       |
| 🟩  | `DELETE` | `/api/courses/{id}`                        | المدرس   | Soft Delete                                                                                                                   |
| 🟩  | `POST`   | `/api/courses/{id}/thumbnail`              | المدرس   | multipart: صورة الغلاف (jpg/png/webp، حد 2MB)                                                                                 |
| 🟩  | `PATCH`  | `/api/courses/{id}/publish`                | المدرس   | نشر (يتحقق من وجود درس واحد على الأقل)                                                                                        |
| 🟩  | `PATCH`  | `/api/courses/{id}/unpublish`              | المدرس   | إلغاء النشر                                                                                                                   |
| 🟩  | `POST`   | `/api/courses/{id}/access-code/regenerate` | المدرس   | يولّد كودًا جديدًا ← `accessCode, accessCodeUpdatedAt`. القديم يتوقف للمنضمين الجدد فقط                                       |
| 🟩  | `PATCH`  | `/api/courses/{id}/settings`               | المدرس   | body: `certificateEnabled, reviewRequiredForCertificate`                                                                      |
| 🟩  | `GET`    | `/api/courses/{id}/students`               | المدرس   | المسجلون في الكورس + `progressPercent, completedAt, certificateStatus` (الأخيران `null` لمن لم ينهِ)                          |

#### الأقسام والدروس

|     | Method   | Route                                       | الصلاحية | الوصف / الحقول                                                         |
| --- | -------- | ------------------------------------------- | -------- | ---------------------------------------------------------------------- |
| 🟩  | `POST`   | `/api/courses/{courseId}/sections`          | المدرس   | body: `title`                                                          |
| 🟩  | `PUT`    | `/api/sections/{id}`                        | المدرس   | تعديل العنوان                                                          |
| 🟩  | `DELETE` | `/api/sections/{id}`                        | المدرس   | حذف القسم ودروسه                                                       |
| 🟩  | `PUT`    | `/api/courses/{courseId}/sections/reorder`  | المدرس   | body: `[{id, sortOrder}]`                                              |
| 🟩  | `POST`   | `/api/sections/{sectionId}/lessons`         | المدرس   | body: `title, lessonType, contentUrl?, textContent?, durationSeconds?` |
| 🟩  | `PUT`    | `/api/lessons/{id}`                         | المدرس   | تعديل الدرس                                                            |
| 🟩  | `DELETE` | `/api/lessons/{id}`                         | المدرس   |                                                                        |
| 🟩  | `PUT`    | `/api/sections/{sectionId}/lessons/reorder` | المدرس   | body: `[{id, sortOrder}]`                                              |
| 🟩  | `POST`   | `/api/lessons/{id}/file`                    | المدرس   | multipart: رفع PDF للدرس (حد 20MB)                                     |
| 🟩  | `GET`    | `/api/lessons/{id}/file`                    | المدرس   | عرض/تحميل ملف الدرس للمعاينة                                           |

### 9.5 تجربة الطالب Student

|     | Method | Route                                | الصلاحية | الوصف / الحقول                                                                                                                       |
| --- | ------ | ------------------------------------ | -------- | ------------------------------------------------------------------------------------------------------------------------------------ |
| 🟩  | `GET`  | `/api/student/explore`               | الطالب   | query: `search, page` ← كورسات **مستوى الطالب** المنشورة فقط + `isEnrolled, progressPercent`                                         |
| 🟩  | `GET`  | `/api/student/courses/{id}`          | الطالب   | تفاصيل الكورس وفهرس الأقسام والدروس (عناوين فقط). `403` إن لم يطابق المستوى                                                          |
| 🟩  | `POST` | `/api/student/courses/{id}/enroll`   | الطالب   | body: `accessCode` ← `enrollmentId, courseId, alreadyEnrolled`. أخطاء: `INVALID_ACCESS_CODE`, `LEVEL_MISMATCH`, `ACCESS_CODE_LOCKED` |
| 🟩  | `POST` | `/api/student/courses/join`          | الطالب   | body: `accessCode` ← الانضمام بالكود فقط (يحدد السيرفر الكورس من الكود)                                                              |
| 🟩  | `GET`  | `/api/student/my-courses`            | الطالب   | الكورسات المسجَّل فيها مع التقدّم والحالة                                                                                            |
| 🟩  | `GET`  | `/api/student/courses/{id}/learn`    | الطالب   | محتوى الكورس الكامل مع حالة كل درس + `resumeLessonId` (أول درس غير مكتمل)                                                            |
| 🟩  | `POST` | `/api/student/lessons/{id}/complete` | الطالب   | تعليم الدرس مكتملًا + إعادة حساب التقدّم + فحص الإنهاء                                                                               |
| 🟩  | `PUT`  | `/api/student/lessons/{id}/position` | الطالب   | body: `seconds` لحفظ موضع الفيديو                                                                                                    |
| 🟩  | `GET`  | `/api/student/home`                  | الطالب   | ملخص: آخر كورس، تقدّمه، شهادات متاحة، تقييمات معلّقة، غير المقروء                                                                    |
| 🟩  | `GET`  | `/api/student/lessons/{id}/file`     | الطالب   | بثّ ملف PDF الدرس (للمسجَّل في الكورس فقط)                                                                                           |

### 9.6 الاختبارات Quizzes

#### بناء الاختبار (المدرس)

|     | Method   | Route                                 | الصلاحية | الوصف / الحقول                                                                                                                             |
| --- | -------- | ------------------------------------- | -------- | ------------------------------------------------------------------------------------------------------------------------------------------ |
| 🟩  | `POST`   | `/api/courses/{courseId}/quizzes`     | المدرس   | body: `title, sectionId?, passingPercent, timeLimitMinutes?, maxAttempts?, shuffleQuestions, showCorrectAnswers, isRequiredForCertificate` |
| 🟩  | `GET`    | `/api/quizzes/{id}`                   | المدرس   | الكويز بأسئلته واختياراته مع الإجابات الصحيحة                                                                                              |
| 🟩  | `PUT`    | `/api/quizzes/{id}`                   | المدرس   | تعديل الإعدادات                                                                                                                            |
| 🟩  | `DELETE` | `/api/quizzes/{id}`                   | المدرس   |                                                                                                                                            |
| 🟩  | `PATCH`  | `/api/quizzes/{id}/publish`           | المدرس   | يتطلب سؤالًا واحدًا على الأقل وإجابة صحيحة لكل سؤال                                                                                        |
| 🟩  | `PATCH`  | `/api/quizzes/{id}/unpublish`         | المدرس   | إلغاء نشر الاختبار (مسار مضاف أثناء التنفيذ)                                                                                               |
| 🟩  | `POST`   | `/api/quizzes/{id}/questions`         | المدرس   | body: `text, questionType, points, imageUrl?, explanation?, options[{text, isCorrect}]`                                                    |
| 🟩  | `PUT`    | `/api/questions/{id}`                 | المدرس   | تعديل السؤال واختياراته                                                                                                                    |
| 🟩  | `DELETE` | `/api/questions/{id}`                 | المدرس   |                                                                                                                                            |
| 🟩  | `PUT`    | `/api/quizzes/{id}/questions/reorder` | المدرس   | body: `[{id, sortOrder}]`                                                                                                                  |
| 🟩  | `GET`    | `/api/quizzes/{id}/attempts`          | المدرس   | نتائج الطلاب: `student, attemptNumber, percent, isPassed, submittedAt` + متوسط ونسبة النجاح                                                |

#### حل الاختبار (الطالب)

|     | Method | Route                                      | الصلاحية | الوصف / الحقول                                                                  |
| --- | ------ | ------------------------------------------ | -------- | ------------------------------------------------------------------------------- |
| 🟩  | `GET`  | `/api/student/quizzes/{id}`                | الطالب   | بيانات الكويز (بدون الإجابات) وعدد المحاولات المتبقية وأفضل نتيجة               |
| 🟩  | `POST` | `/api/student/quizzes/{id}/start`          | الطالب   | ينشئ محاولة (أو يعيد المفتوحة) ويعيد الأسئلة بدون `isCorrect`                   |
| 🟩  | `POST` | `/api/student/attempts/{attemptId}/submit` | الطالب   | body: `answers[{questionId, optionIds[]}]` ← `percent, isPassed` ويُفحص الإنهاء |
| 🟩  | `GET`  | `/api/student/attempts/{attemptId}`        | الطالب   | نتيجة المحاولة (ومراجعة الإجابات لو `showCorrectAnswers`)                       |

### 9.7 الشهادات Certificates

|     | Method | Route                                     | الصلاحية | الوصف / الحقول                                                                          |
| --- | ------ | ----------------------------------------- | -------- | --------------------------------------------------------------------------------------- |
| 🟩  | `GET`  | `/api/student/certificates`               | الطالب   | شهاداتي: `Available` و`Claimed`                                                         |
| 🟩  | `POST` | `/api/student/certificates/{id}/claim`    | الطالب   | استلام الشهادة ← `Claimed` + إشعار المدرس                                               |
| 🟩  | `GET`  | `/api/student/certificates/{id}/download` | الطالب   | ملف PDF (للشهادة المستلَمة فقط)                                                         |
| 🟩  | `GET`  | `/api/teacher/certificates`               | المدرس   | query: `courseId, studentId, status, from, to, page` ← من أنهى الكورس ومن استلم الشهادة |
| 🟩  | `GET`  | `/api/certificates/verify/{number}`       | عام      | التحقق من رقم الشهادة (المستلَمة فقط): اسم الطالب، الكورس، التاريخ                      |

### 9.8 المذكرات Notes

|     | Method  | Route                               | الصلاحية | الوصف / الحقول                                                       |
| --- | ------- | ----------------------------------- | -------- | -------------------------------------------------------------------- |
| 🟩  | `POST`  | `/api/student/notes`                | الطالب   | body: `courseId, message?`                                           |
| 🟩  | `GET`   | `/api/student/notes`                | الطالب   | طلباتي وحالتها وملفات المستلَم منها                                  |
| 🟩  | `GET`   | `/api/student/notes/files/{fileId}` | الطالب   | تحميل ملف (يتحقق أنه ملف طلبه)                                       |
| 🟩  | `GET`   | `/api/teacher/notes`                | المدرس   | query: `status, courseId, studentId, page`                           |
| 🟩  | `GET`   | `/api/teacher/notes/{id}`           | المدرس   | تفاصيل الطلب                                                         |
| 🟩  | `POST`  | `/api/teacher/notes/{id}/deliver`   | المدرس   | multipart: `files[]` + `reply?` ← Delivered + إشعار وإيميل بالمرفقات |
| 🟩  | `PATCH` | `/api/teacher/notes/{id}/reject`    | المدرس   | body: `reply?`                                                       |

### 9.9 الشات Chat (REST)

|     | Method | Route                                      | الصلاحية  | الوصف / الحقول                                           |
| --- | ------ | ------------------------------------------ | --------- | -------------------------------------------------------- |
| 🟩  | `GET`  | `/api/chat/conversations`                  | المدرس    | قائمة المحادثات: الطالب، آخر رسالة، غير المقروء، متصل/لا |
| 🟩  | `POST` | `/api/chat/conversations/with/{studentId}` | المدرس    | يبدأ أو يجلب محادثة مع طالب                              |
| 🟩  | `GET`  | `/api/chat/conversation`                   | الطالب    | محادثة الطالب مع المدرس (تُنشأ إن لم توجد)               |
| 🟩  | `GET`  | `/api/chat/conversations/{id}/messages`    | أي مستخدم | query: `beforeId, take=30` للتحميل بالصفحات              |
| 🟩  | `POST` | `/api/chat/conversations/{id}/messages`    | أي مستخدم | body: `content` (احتياط عند انقطاع SignalR)              |
| 🟩  | `POST` | `/api/chat/conversations/{id}/attachment`  | أي مستخدم | multipart: مرفق (صورة/PDF، حد 10MB)                      |
| 🟩  | `POST` | `/api/chat/conversations/{id}/read`        | أي مستخدم | تعليم رسائل المحادثة مقروءة وتصفير العدّاد               |
| 🟩  | `GET`  | `/api/chat/unread-count`                   | أي مستخدم | إجمالي غير المقروء `{count}`                             |
| 🟩  | `GET`  | `/api/chat/attachments/{messageId}`        | أي مستخدم | تحميل مرفق رسالة (لطرفي المحادثة فقط)                    |

### 9.10 الإشعارات Notifications

|     | Method   | Route                             | الصلاحية  | الوصف / الحقول                      |
| --- | -------- | --------------------------------- | --------- | ----------------------------------- |
| 🟩  | `GET`    | `/api/notifications`              | أي مستخدم | query: `unreadOnly, page, pageSize` |
| 🟩  | `GET`    | `/api/notifications/unread-count` | أي مستخدم | عدد غير المقروء للجرس `{count}`     |
| 🟩  | `PATCH`  | `/api/notifications/{id}/read`    | أي مستخدم | تعليم إشعار مقروءًا                 |
| 🟩  | `POST`   | `/api/notifications/read-all`     | أي مستخدم | تعليم الكل مقروءًا                  |
| 🟩  | `DELETE` | `/api/notifications/{id}`         | أي مستخدم |                                     |

### 9.11 لوحة التحكم والملف الشخصي

|     | Method | Route                    | الصلاحية  | الوصف / الحقول                                                                                                                                                                                                                                                              |
| --- | ------ | ------------------------ | --------- | --------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------- |
| 🟩  | `GET`  | `/api/teacher/dashboard` | المدرس    | `totals{students, courses, publishedCourses, enrollments, certificatesClaimed, pendingNotes, unreadMessages, newReviews, averageRating}`، `enrollmentsLast30Days[]`، `studentsPerLevel[]`، `topCourses[]`، `latestEnrollments[]`، `latestCertificates[]`، `latestReviews[]` |
| 🟩  | `GET`  | `/api/profile`           | أي مستخدم | الملف الشخصي                                                                                                                                                                                                                                                                |
| 🟩  | `PUT`  | `/api/profile`           | أي مستخدم | تعديل الاسم والهاتف (والإيميل للمدرس فقط)                                                                                                                                                                                                                                   |
| 🟩  | `POST` | `/api/profile/avatar`    | أي مستخدم | multipart: صورة شخصية                                                                                                                                                                                                                                                       |
| 🟩  | `GET`  | `/health`                | عام       | فحص صحة التطبيق والاتصال بالداتابيز                                                                                                                                                                                                                                         |

### 9.12 التقييمات Reviews

|     | Method  | Route                              | الصلاحية | الوصف / الحقول                                                                                                                                                                                                                 |
| --- | ------- | ---------------------------------- | -------- | ------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------ |
| 🟩  | `GET`   | `/api/student/courses/{id}/review` | الطالب   | تقييمي للكورس (أو `null`) + `canReview` (الكورس منتهٍ)                                                                                                                                                                         |
| 🟩  | `POST`  | `/api/student/courses/{id}/review` | الطالب   | body: `rating(1-5), contentRating?, explanationRating?, likedText?, improveText?, wouldRecommend?, isAnonymous`، والرد `201`                                                                                                   |
| 🟩  | `PUT`   | `/api/student/courses/{id}/review` | الطالب   | تعديل التقييم نفسه                                                                                                                                                                                                             |
| 🟩  | `GET`   | `/api/student/reviews/pending`     | الطالب   | الكورسات المنتهية التي لم تُقيَّم بعد (لعرض نموذج التقييم)                                                                                                                                                                     |
| 🟩  | `GET`   | `/api/teacher/reviews`             | المدرس   | query: `courseId, rating, hasComment, unseenOnly, from, to, page` ← `id, courseTitle, rating, contentRating, explanationRating, likedText, improveText, wouldRecommend, createdAt, isSeen, student` (`student = null` للمجهول) |
| 🟩  | `GET`   | `/api/teacher/reviews/summary`     | المدرس   | query: `courseId?, from?, to?` ← `count, averageRating, distribution{1..5}, avgContent, avgExplanation, recommendPercent, monthlyTrend[], perCourse[]`                                                                         |
| 🟩  | `PATCH` | `/api/teacher/reviews/{id}/seen`   | المدرس   | تعليم تقييم كمقروء                                                                                                                                                                                                             |
| 🟩  | `POST`  | `/api/teacher/reviews/seen-all`    | المدرس   | `courseId?` (query) تعليم الكل كمقروء ← `{marked}`                                                                                                                                                                             |

## 10) الوقت الفعلي (SignalR) — `/hubs/app`

Hub واحد `AppHub` على `/hubs/app` يخدم الشات والإشعارات عبر اتصال WebSocket واحد لكل مستخدم. المصادقة بنفس الـ JWT ويُمرَّر في `?access_token=` عند الاتصال.

### المجموعات (Groups)

- 🟩 عند الاتصال يُضاف المستخدم إلى مجموعة خاصة به `user-{id}` تُستخدم لدفع الإشعارات والرسائل إليه.
- 🟩 لا حاجة لمجموعات للمحادثات لأن كل محادثة بين طرفين معروفين.

### الدوال التي يستدعيها العميل (Client → Server)

|     | الدالة        | المعاملات                | الوظيفة                                                                                                      |
| --- | ------------- | ------------------------ | ------------------------------------------------------------------------------------------------------------ |
| 🟩  | `SendMessage` | conversationId, content  | يحفظ الرسالة، يحدّث العدّادات، يدفعها للطرف الآخر، وينشئ إشعارًا (+ إيميل عند الشروط) ويرجّع الرسالة للمرسِل |
| 🟩  | `MarkAsRead`  | conversationId           | يعلّم الرسائل مقروءة ويبلّغ المرسِل                                                                          |
| 🟩  | `Typing`      | conversationId, isTyping | مؤشر "يكتب الآن" للطرف الآخر                                                                                 |

### الأحداث التي يستقبلها العميل (Server → Client)

|     | الحدث                 | البيانات                                                  | الاستخدام في Angular                        |
| --- | --------------------- | --------------------------------------------------------- | ------------------------------------------- |
| 🟩  | `ReceiveMessage`      | message{id, conversationId, senderId, content, sentAt}    | يضاف للمحادثة المفتوحة أو يزيد العدّاد      |
| 🟩  | `MessagesRead`        | conversationId, readAt                                    | يحوّل علامة الرسائل إلى "مقروءة"            |
| 🟩  | `UserTyping`          | conversationId, isTyping                                  | يظهر مؤشر الكتابة                           |
| 🟩  | `ReceiveNotification` | notification{id, type, title, body, actionUrl, createdAt} | يضاف لقائمة الجرس ويزيد العدّاد ويظهر Toast |
| 🟩  | `UnreadCountChanged`  | notifications, messages                                   | تحديث شارات الجرس والشات                    |
| 🟩  | `PresenceChanged`     | userId, isOnline                                          | نقطة "متصل" بجانب الطالب                    |

### في Angular (الفرونت — لم يبدأ بعد)

- ⬜ خدمة `RealtimeService` واحدة تدير الاتصال (`HubConnectionBuilder` مع `withAutomaticReconnect`) وتعرض الأحداث كـ **Signals**.
- ⬜ `NotificationStore` و`ChatStore` يخزّنان الحالة في Signals مع `OnPush` فيتحدث الـ UI فورًا بلا Reload.
- ⬜ عند إعادة الاتصال تُجلب الرسائل والإشعارات الفائتة عبر REST.
- ⬜ يُغلق الاتصال عند تسجيل الخروج.

## 11) الإشعارات والإيميلات

### مصفوفة الأحداث

كل الأحداث متوصّلة في الباك (إشعار + إيميل حسب الجدول) وعليها اختبارات تكامل (`NotificationFlowTests`).

|     | الحدث                          | المستلم | إشعار الموقع | إيميل                    | رابط الإشعار                         |
| --- | ------------------------------ | ------- | ------------ | ------------------------ | ------------------------------------ |
| 🟩  | طالب دخل كورسًا بكوده          | المدرس  | ✔            | ✔                        | `/teacher/courses/{id}?tab=students` |
| 🟩  | طالب أرسل رسالة                | المدرس  | ✔            | ✔ (مع Throttling)        | `/teacher/chat?student={id}`         |
| 🟩  | المدرس رد في الشات             | الطالب  | ✔            | ✔ (مع Throttling)        | `/student/chat`                      |
| 🟩  | طالب طلب مذكرة                 | المدرس  | ✔            | ✔                        | `/teacher/notes`                     |
| 🟩  | المدرس سلّم المذكرة            | الطالب  | ✔            | ✔ + مرفقات (أقل من 10MB) | `/student/notes`                     |
| 🟩  | المدرس رفض الطلب               | الطالب  | ✔            | ✔                        | `/student/notes`                     |
| 🟩  | الشهادة أصبحت متاحة            | الطالب  | ✔            | اختياري                  | `/student/certificates`              |
| 🟩  | الطالب أنهى الكورس (طلب تقييم) | الطالب  | ✔            | ✔                        | `/student/courses/{id}/review`       |
| 🟩  | الطالب أرسل تقييمًا            | المدرس  | ✔            | ✔                        | `/teacher/reviews`                   |
| 🟩  | الطالب استلم الشهادة           | المدرس  | ✔            | ✔                        | `/teacher/certificates`              |
| 🟩  | إنشاء حساب طالب                | الطالب  | —            | اختياري (ترحيب)          | `/login`                             |

### مسار الحدث

```text
حدث (مثال: طالب دخل كورسًا)  ←  NotificationService
   ├─ 1) حفظ في Notifications  ←  Push عبر SignalR إلى المجموعة user-{id}
   └─ 2) صف في EmailOutbox (Pending) + إشارة في Channel  ←  EmailOutboxWorker  ←  SMTP (Gmail)
```

### طابور الإيميل (Outbox Pattern)

- 🟩 الخدمة لا ترسل الإيميل داخل الـ Request؛ تكتب صفًا في `EmailOutbox` وتدفع إشارة في `Channel<EmailJob>`.
- 🟩 `EmailOutboxWorker` (BackgroundService) يقرأ من الـ Channel، ويقرأ الصفوف `Pending` عند بدء التشغيل حتى لا يضيع شيء بعد إعادة التشغيل.
- 🟩 الإرسال عبر `MailKit` إلى Gmail SMTP (`smtp.gmail.com:587` STARTTLS) باستخدام **App Password** وليس كلمة مرور الحساب. _(اتجرّب بإيميلات حقيقية)_
- 🟩 عند الفشل: إعادة محاولة بتأخير متزايد (1 / 5 / 15 / 60 دقيقة) حتى 5 محاولات، ثم `Failed` مع حفظ الخطأ. _(إعادة المحاولة عند فشل SMTP مؤقت لم تُجرَّب يدويًا)_
- 🟩 قوالب الإيميل HTML بتخطيط موحّد RTL وزر يفتح الصفحة المناسبة. _(عربي فقط حاليًا: جدول Users ليس فيه لغة للمستلم)_

### قوالب الإيميل والشهادة

#### 17.1 قوالب الإيميل

القالب الموحّد `_layout.html` + `_default.html` (رأس باسم المنصة، نص، زر، تذييل، RTL) يغطّي كل الأحداث؛ نص وزر كل حدث من الكود. لتصميم خاص بحدث: ضيف ملف `{اسم الحدث}.html` ويُستخدم تلقائيًا بدون تعديل كود.

|     | الحدث / القالب         | المستلم | العنوان                                | المتغيرات                                   | الزر           |
| --- | ---------------------- | ------- | -------------------------------------- | ------------------------------------------- | -------------- |
| 🟩  | `StudentEnrolled`      | المدرس  | تسجيل جديد: {student} في {course}      | student, course, time                       | فتح الكورس     |
| 🟩  | `ChatToTeacher`        | المدرس  | رسالة جديدة من {student}               | student, preview                            | فتح المحادثة   |
| 🟩  | `ChatToStudent`        | الطالب  | رد جديد من المدرس                      | preview                                     | فتح المحادثة   |
| 🟩  | `NoteRequested`        | المدرس  | طلب مذكرة جديد من {student}            | student, course, message                    | فتح الطلبات    |
| 🟩  | `NoteDelivered`        | الطالب  | تم تسليم مذكرة {course}                | course, reply (+ ملفات مرفقة)               | تحميل المذكرة  |
| 🟩  | `NoteRejected`         | الطالب  | بخصوص طلب مذكرة {course}               | course, reply                               | فتح مذكراتي    |
| 🟩  | `CertificateAvailable` | الطالب  | مبروك! شهادتك جاهزة                    | course                                      | استلام الشهادة |
| 🟩  | `CertificateClaimed`   | المدرس  | {student} أنهى {course} واستلم الشهادة | student, course, number                     | فتح الشهادات   |
| 🟩  | `ReviewRequested`      | الطالب  | شاركنا رأيك في كورس {course}           | course                                      | تقييم الكورس   |
| 🟩  | `ReviewSubmitted`      | المدرس  | تقييم جديد على {course} ({rating}/5)   | course, rating, student أو "مجهول", preview | فتح التقييمات  |
| 🟩  | `WelcomeStudent`       | الطالب  | مرحبًا بك في المنصة                    | fullName, userName, loginUrl                | تسجيل الدخول   |

إيميل `WelcomeStudent` **لا يحتوي كلمة المرور** افتراضيًا؛ المدرس يسلّمها للطالب بنفسه.

ملفات المذكرات الأقل من 10MB (إجمالًا) تُرفق بالإيميل، وما زاد يُرسل برابط تحميل داخل الموقع يتطلب تسجيل الدخول.

#### 17.2 تصميم الشهادة

|     | البند       | التفاصيل                                                                                                                                                                                         |
| --- | ----------- | ------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------ |
| 🟩  | المقاس      | A4 أفقي (Landscape)، اتجاه RTL.                                                                                                                                                                  |
| 🟩  | المحتوى     | العنوان "شهادة إتمام"، نص "تشهد المنصة بأن الطالب"، **اسم الطالب** بخط كبير، "قد أتمّ بنجاح كورس"، **اسم الكورس**، التاريخ، **رقم الشهادة**، خط توقيع باسم المدرس، **QR Code** يفتح رابط التحقق. |
| 🟩  | رابط التحقق | `{PublicBaseUrl}/verify/{certificateNumber}` (صفحة عامة في Angular تستدعي `GET /api/certificates/verify/{number}`).                                                                              |
| 🟩  | رقم الشهادة | صيغة `LMS-YYYY-XXXXXX` (6 خانات عشوائية من أحرف وأرقام، فريد).                                                                                                                                   |
| 🟩  | التوليد     | `QuestPDF` مع تضمين خط **Cairo** داخل المشروع لضمان العربية الصحيحة. تُولَّد عند كل تحميل بدون Cache، ولا تُحفظ نسخة على القرص. (الشكل اتجرّب واتعتمد)                                           |
| 🟩  | الهوية      | الألوان والشعار داخل `CertificatePdfGenerator`؛ لو العميل لديه تصميم خاص يُستبدل التصميم فقط. اسم المدرس على الشهادة من `Users.FullName`.                                                        |

## 12) قواعد التحقق (Validation) والملفات

تُنفَّذ بـ FluentValidation في السيرفر، وتُكرَّر في الواجهة (Reactive Forms) لتحسين التجربة فقط، والسيرفر هو المرجع.

### الحقول

|     | الكيان / الحقل                             | القاعدة                                                                                          |
| --- | ------------------------------------------ | ------------------------------------------------------------------------------------------------ |
| 🟩  | الطالب: `fullName`                         | مطلوب، من 2 إلى 150 حرفًا                                                                        |
| 🟩  | الطالب: `userName`                         | مطلوب، 3–50، حروف إنجليزية وأرقام و`. _ -` فقط، فريد (غير حساس لحالة الأحرف)، يُخزَّن lower-case |
| 🟩  | الطالب: `email`                            | مطلوب، صيغة صحيحة، حتى 256، ويُفحص ضد الأخطاء الإملائية الشائعة (`gamil.com`...)                 |
| 🟩  | الطالب: `phone`                            | اختياري، أرقام و`+` فقط، من 7 إلى 20                                                             |
| 🟩  | `password`                                 | 8 أحرف على الأقل، تحتوي حرفًا ورقمًا، حتى 64                                                     |
| 🟩  | `levelId`                                  | يجب أن يكون موجودًا ونشطًا                                                                       |
| 🟩  | المستوى: `name`                            | مطلوب، حتى 100، فريد                                                                             |
| 🟩  | الكورس: `title`                            | مطلوب، 3–200                                                                                     |
| 🟩  | الكورس: `shortDescription`                 | حتى 500                                                                                          |
| 🟩  | القسم / الدرس: `title`                     | مطلوب، حتى 200                                                                                   |
| 🟩  | الدرس (Video)                              | `contentUrl` رابط https من النطاقات المسموحة (Bunny)                                             |
| 🟩  | الدرس (Pdf)                                | ملف PDF مرفوع                                                                                    |
| 🟩  | الدرس (Text)                               | `textContent` غير فارغ ويُنظَّف من الـ HTML الخطر                                                |
| 🟩  | الكويز: `passingPercent`                   | من 1 إلى 100                                                                                     |
| 🟩  | الكويز: `timeLimitMinutes` / `maxAttempts` | فارغ أو أكبر من صفر                                                                              |
| 🟩  | السؤال: `points`                           | أكبر من 0 وحتى 100                                                                               |
| 🟩  | السؤال SingleChoice                        | 2 اختيارات على الأقل وإجابة صحيحة **واحدة بالضبط**                                               |
| 🟩  | السؤال MultipleChoice                      | 3 اختيارات على الأقل وإجابة صحيحة **واحدة أو أكثر**                                              |
| 🟩  | السؤال TrueFalse                           | اختياران بالضبط وإجابة صحيحة واحدة                                                               |
| 🟩  | الرسالة: `content`                         | من 1 إلى 4000 (أو مرفق)                                                                          |
| 🟩  | طلب المذكرة: `message`                     | حتى 1000                                                                                         |
| 🟩  | رد المدرس: `reply`                         | حتى 1000                                                                                         |
| 🟩  | كود الدخول: `accessCode`                   | مطلوب، يُنظَّف (trim + أحرف كبيرة + إزالة `-` والمسافات)، 8 أحرف من الأبجدية المسموحة            |
| 🟩  | التقييم: `rating`                          | مطلوب، عدد صحيح من 1 إلى 5                                                                       |
| 🟩  | `contentRating` / `explanationRating`      | اختياري، من 1 إلى 5                                                                              |
| 🟩  | `likedText` / `improveText`                | اختياري، حتى 2000 حرف لكل حقل (تُنظَّف من الـ HTML)                                              |
| 🟩  | `wouldRecommend` / `isAnonymous`           | منطقيان، الافتراضي `isAnonymous = false`                                                         |

### الملفات المسموحة

|     | الاستخدام                    | الأنواع                        | الحد الأقصى          | مكان الحفظ                       |
| --- | ---------------------------- | ------------------------------ | -------------------- | -------------------------------- |
| 🟩  | غلاف الكورس / الصورة الشخصية | jpg, png, webp                 | 2 MB / 1 MB          | `wwwroot/uploads` (عام)          |
| 🟩  | ملف درس PDF                  | pdf                            | 20 MB                | `App_Data/private/lessons` (خاص) |
| 🟩  | مرفق الشات                   | jpg, png, webp, pdf            | 10 MB                | `App_Data/private/chat` (خاص)    |
| 🟩  | ملفات المذكرات               | pdf, docx, pptx, zip, jpg, png | 25 MB للملف، 5 ملفات | `App_Data/private/notes` (خاص)   |
| —   | الشهادات المولَّدة           | pdf                            | —                    | _(غير مستخدم: الشهادة لا تُحفظ)_ |

يُتحقق من **الامتداد والـ ContentType والـ Magic Bytes**، وتُسمّى الملفات بـ GUID ويُحفظ الاسم الأصلي في الداتابيز فقط. الحد الكلي للطلب 30 MB.

## 13) معايير الـ API وأكواد الأخطاء

### 13.1 الاتفاقيات العامة

|     | البند         | القاعدة                                                                                                                           |
| --- | ------------- | --------------------------------------------------------------------------------------------------------------------------------- |
| 🟩  | صيغة البيانات | JSON بأسماء `camelCase`، والـ Enums تُرسل كنصوص (مثل `"Video"`, `"Student"`) عبر `JsonStringEnumConverter`.                       |
| 🟩  | التواريخ      | ISO 8601 بتوقيت UTC مثل `2026-10-24T12:30:00Z`، وتُحوَّل لتوقيت المستخدم في الواجهة.                                              |
| 🟩  | الترقيم       | query: `page` (يبدأ من 1) و`pageSize` (الافتراضي 20 والحد الأقصى 100). الرد: `{ items, total, page, pageSize }`.                  |
| 🟩  | النجاح        | `200` للجلب والتعديل، `201` للإنشاء، و`204` لما لا يرجع محتوى (راجع `FRONTEND_GUIDE.md`).                                         |
| 🟩  | الأخطاء       | `ProblemDetails` مع حقل إضافي `code` (نص ثابت للترجمة) و`traceId`، وللتحقق حقل `errors` (اسم الحقل ← رسائل).                      |
| 🟩  | رفع الملفات   | `multipart/form-data`. حجم زائد ← `413`، نوع غير مسموح ← `415`.                                                                   |
| 🟩  | التزامن       | العمليات الحساسة (التسجيل، تسليم الكويز، استلام الشهادة) ذرّية (`SaveChanges` واحدة) وبفهارس فريدة وتحقق من التكرار (Idempotent). |

### 13.2 أكواد الأخطاء (code)

|     | الكود                                      | HTTP      | المعنى                                                            |
| --- | ------------------------------------------ | --------- | ----------------------------------------------------------------- |
| 🟩  | `VALIDATION_ERROR`                         | 400       | مدخلات غير صالحة (التفاصيل في `errors`)                           |
| 🟩  | `INVALID_CREDENTIALS`                      | 401       | اسم المستخدم أو كلمة المرور خطأ (رسالة موحّدة لا تكشف أيهما)      |
| 🟩  | `ACCOUNT_DISABLED`                         | 403       | الحساب معطّل                                                      |
| 🟩  | `ACCOUNT_LOCKED`                           | 403       | قُفل مؤقتًا بعد محاولات فاشلة                                     |
| 🟩  | `PASSWORD_CHANGE_REQUIRED`                 | 403       | يجب تغيير كلمة المرور أولًا (مضاف أثناء التنفيذ)                  |
| 🟩  | `FORBIDDEN`                                | 403       | لا يملك الصلاحية أو المورد ليس له                                 |
| 🟩  | `LEVEL_MISMATCH`                           | 403       | الكورس ليس من مستوى الطالب                                        |
| 🟩  | `COURSE_NOT_PUBLISHED`                     | 409       | الكورس غير منشور                                                  |
| 🟩  | `NOT_ENROLLED`                             | 403       | الطالب غير مسجَّل في الكورس                                       |
| 🟩  | `USERNAME_TAKEN`                           | 409       | اسم المستخدم مستخدم بالفعل                                        |
| 🟩  | `LEVEL_IN_USE`                             | 409       | المستوى مرتبط بطلاب أو كورسات                                     |
| 🟩  | `ATTEMPTS_EXCEEDED`                        | 409       | تجاوز عدد المحاولات المسموح                                       |
| 🟩  | `ATTEMPT_ALREADY_SUBMITTED`                | 409       | المحاولة سُلّمت من قبل                                            |
| 🟩  | `ATTEMPT_NOT_SUBMITTED`                    | 409       | نتيجة محاولة لم تُسلَّم (مضاف أثناء التنفيذ)                      |
| 🟩  | `QUIZ_HAS_ATTEMPTS`                        | 409       | لا يمكن حذف/تعديل بنية كويز عليه محاولات                          |
| 🟩  | `NOTE_ALREADY_PENDING`                     | 409       | يوجد طلب مذكرة معلّق لنفس الكورس                                  |
| 🟩  | `NOTE_NOT_PENDING`                         | 409       | الطلب اتعالج قبل كده (مضاف أثناء التنفيذ)                         |
| 🟩  | `CERT_NOT_AVAILABLE`                       | 409       | الشهادة غير متاحة أو لم تُستلَم                                   |
| 🟩  | `COURSE_INCOMPLETE`                        | 409       | لم تُستوفَ شروط إنهاء الكورس                                      |
| 🟩  | `INVALID_ACCESS_CODE`                      | 400       | كود دخول الكورس غير صحيح (يُرجع `attemptsLeft`)                   |
| 🟩  | `ACCESS_CODE_LOCKED`                       | 429       | تجاوز محاولات الكود الخاطئة، قفل مؤقت (يُرجع `retryAfterSeconds`) |
| 🟩  | `REVIEW_NOT_ALLOWED`                       | 409       | لا يمكن التقييم قبل إنهاء الكورس                                  |
| 🟩  | `REVIEW_ALREADY_EXISTS`                    | 409       | يوجد تقييم لنفس الكورس (التعديل عبر PUT)                          |
| 🟩  | `REVIEW_REQUIRED`                          | 409       | يجب تقديم التقييم قبل استلام الشهادة                              |
| 🟩  | `NOT_FOUND`                                | 404       | غير موجود                                                         |
| 🟩  | `FILE_TOO_LARGE` / `FILE_TYPE_NOT_ALLOWED` | 413 / 415 | قيود الملفات                                                      |
| 🟩  | `RATE_LIMITED`                             | 429       | تجاوز الحد المسموح من الطلبات                                     |

## 14) الأمان

|     | المجال             | الإجراء                                                                                                                                                                        |
| --- | ------------------ | ------------------------------------------------------------------------------------------------------------------------------------------------------------------------------ |
| 🟩  | كلمات المرور       | تخزين Hash بـ `PasswordHasher` (PBKDF2)، حد أدنى 8 أحرف، إجبار تغييرها في أول دخول (من السيرفر على الـ API والـ Hub)، إعادة التعيين من المدرس فقط.                             |
| 🟩  | الجلسات            | Access Token قصير (30 دقيقة) + Refresh Token بـ Rotation يُخزَّن Hash منه مع كشف إعادة الاستخدام، وسحبها عند التعطيل أو تغيير كلمة المرور.                                     |
| 🟩  | محاولات الدخول     | قفل مؤقت بعد 5 محاولات فاشلة + `Rate Limiting` على `/auth/login` (10 في الدقيقة).                                                                                              |
| 🟩  | كود الكورس         | 8 أحرف عشوائية (`RandomNumberGenerator`)، حد 5 محاولات خاطئة/10 دقائق لكل طالب + `Rate Limiting` على مسارات الانضمام، لا يظهر في أي رد للطالب، ولا يُسجَّل كاملًا في السجلات.  |
| 🟩  | التقييم المجهول    | السيرفر لا يُرجع اسم الطالب أو معرّفه للمدرس لو `isAnonymous`، حتى في الإشعارات واللوحة.                                                                                       |
| 🟩  | الصلاحيات          | Policies (`TeacherOnly`, `StudentOnly`) + فحص **ملكية المورد** والمستوى داخل الخدمات (مغطّى باختبارات التكامل).                                                                |
| 🟩  | السيرفر هو الحَكَم | فلترة الكورسات بالمستوى، حساب درجات الاختبار، وحالة الشهادة كلها في السيرفر، ولا يُعتمد على الواجهة.                                                                           |
| 🟩  | رفع الملفات        | فحص الامتداد والحجم والـ ContentType والـ Magic Bytes، تسمية عشوائية، حفظ الملفات الخاصة **خارج** `wwwroot` وتقديمها عبر Endpoint يتحقق من الصلاحية، وحذف الملف عند حذف الدرس. |
| 🟩  | SignalR            | JWT إجباري على الـ Hub، والتحقق من أن المرسِل طرف في المحادثة قبل الإرسال، وحد أقصى لطول الرسالة ومعدلها.                                                                      |
| 🟩  | XSS / الحقن        | EF Core Parameterized Queries، وتنظيف HTML لدروس النص والتقييمات (HtmlSanitizer). _(Angular يهرب المخرجات افتراضيًا: جانب الفرونت)_                                            |
| 🟩  | النقل              | HTTPS إجباري + HSTS + Security Headers (HSTS يُتأكد منه بعد النشر). ⬜ CSP تُضاف مع الفرونت.                                                                                   |
| 🟩  | السجلات            | Serilog في ملفات يومية (30 يومًا)، ولا تُسجَّل كلمات المرور أو التوكنات (ولا الـ query string)، وتُتتبَّع أخطاء الإيميل.                                                       |
| 🟩  | فحص الإنتاج        | التطبيق لا يقلع خارج Development لو `Jwt:Key` أو الاتصال أو `PublicBaseUrl` (https) أو كلمة مرور المدرس غير صالحة.                                                             |
| ⬜  | النسخ الاحتياطي    | Backup دوري لقاعدة البيانات ومجلد الملفات (من لوحة الاستضافة بعد النشر).                                                                                                       |

## 15) الإعدادات وبيانات البداية

### 15.1 appsettings.json

```json
{
  "ConnectionStrings": {
    "Default": "Server=<host>;Database=<db>;User Id=<user>;Password=<pwd>;TrustServerCertificate=True;MultipleActiveResultSets=False"
  },
  "Jwt": {
    "Issuer": "LmsPlatform",
    "Audience": "LmsPlatformClients",
    "Key": "<سر عشوائي 32 حرفًا على الأقل>",
    "AccessTokenMinutes": 30,
    "RefreshTokenDays": 14
  },
  "Email": {
    "Host": "smtp.gmail.com",
    "Port": 587,
    "UserName": "<gmail address>",
    "Password": "<Gmail App Password>",
    "FromName": "اسم المنصة",
    "FromAddress": "<gmail address>",
    "MaxAttempts": 5,
    "ChatEmailThrottleMinutes": 10
  },
  "App": { "PublicBaseUrl": "https://example.com", "DefaultLanguage": "ar" },
  "Storage": {
    "PublicRoot": "wwwroot/uploads",
    "PrivateRoot": "App_Data/private"
  },
  "Seed": {
    "TeacherFullName": "اسم المدرس",
    "TeacherUserName": "teacher",
    "TeacherEmail": "<teacher gmail>",
    "TeacherPassword": "<كلمة مرور مؤقتة>"
  },
  "RateLimiting": { "LoginPerMinute": 10, "JoinCodePerMinute": 5 },
  "CourseCode": { "MaxFailedAttempts": 5, "LockMinutes": 10 }
}
```

### 15.2 بيانات البداية (Seed)

|     | ما يُنشأ             | التفاصيل                                                                                                     |
| --- | -------------------- | ------------------------------------------------------------------------------------------------------------ |
| 🟩  | حساب المدرس          | من قسم `Seed` في الإعدادات، `Role = Teacher`، `MustChangePassword = true`. يُنشأ فقط إن لم يوجد أي مدرس.     |
| 🟩  | المستويات الافتراضية | المستوى الأول، الثاني، الثالث (قابلة للتعديل والإضافة من صفحة المستويات).                                    |
| 🟩  | مجلدات الملفات       | إنشاء `uploads/courses` و`uploads/avatars` و`App_Data/private/{lessons,chat,notes,certificates}` إن لم توجد. |
| ⬜  | بيانات تجريبية       | اختياري: كورس وطالب تجريبيان في `Development` فقط (لا تُنفَّذ أبدًا في Production). غير مطلوب للإطلاق.       |

### 15.3 بيئة التطوير المحلية

```bash
# الباك إند
dotnet ef migrations add Initial -p src/LmsPlatform.Infrastructure -s src/LmsPlatform.API
dotnet ef database update          -p src/LmsPlatform.Infrastructure -s src/LmsPlatform.API
dotnet run --project src/LmsPlatform.API      # http://localhost:5206

# الفرونت إند
ng serve --proxy-config proxy.conf.json
```

```json
// proxy.conf.json (الملف الفعلي في الريبو)
{
  "/api": { "target": "http://localhost:5206", "secure": false },
  "/hubs": { "target": "http://localhost:5206", "secure": false, "ws": true },
  "/uploads": { "target": "http://localhost:5206", "secure": false }
}
```

الداتابيز المحلية: SQL Server Express أو LocalDB. في الإنتاج الدومين واحد فلا حاجة لـ CORS، وفي التطوير الـ Proxy يجعل كل شيء على نفس الأصل.

- 🟩 الأسرار (`Jwt:Key` وكلمات المرور) خارج Git: `dotnet user-secrets` محليًا (والإيميل)، و`appsettings.Development.json` متجاهَل، و`appsettings.Production.json` على السيرفر فقط.

## 16) الاختبارات ومعايير القبول

> 🟩 = مؤكَّد في الباك (باختبار آلي أو تجربة يدوية). ⬜ = يحتاج الواجهة، أو لم يُجرَّب بعد.

|     | الوحدة     | السيناريو                                        | النتيجة المتوقعة                                                                                                       |
| --- | ---------- | ------------------------------------------------ | ---------------------------------------------------------------------------------------------------------------------- |
| ⬜  | الدخول     | الطالب يدخل ببيانات صحيحة                        | يُحوَّل إلى Explore، وإن كان `mustChangePassword` يُحوَّل لتغيير كلمة المرور أولًا _(الباك 🟩؛ التحويل من الفرونت)_    |
| 🟩  | الدخول     | بيانات خاطئة 5 مرات                              | رسالة موحّدة ثم قفل مؤقت `ACCOUNT_LOCKED`                                                                              |
| 🟩  | الدخول     | حساب معطّل                                       | يُرفض بـ `ACCOUNT_DISABLED` وتُسحب جلساته                                                                              |
| 🟩  | الصلاحيات  | الطالب يفتح مسار `/teacher/*` أو `/api/students` | 403 _(التحويل إلى `/403` من الفرونت)_                                                                                  |
| 🟩  | الطلاب     | المدرس ينشئ طالبًا بمستوى 2                      | يظهر في القائمة ويستطيع الدخول                                                                                         |
| 🟩  | الطلاب     | اسم مستخدم مكرر                                  | خطأ `USERNAME_TAKEN` في الحقل نفسه                                                                                     |
| 🟩  | المستويات  | حذف مستوى مرتبط بطلاب                            | يُرفض بـ `LEVEL_IN_USE`                                                                                                |
| 🟩  | الكورسات   | نشر كورس بدون دروس                               | يُرفض مع رسالة واضحة                                                                                                   |
| 🟩  | Explore    | طالب مستوى 2                                     | يرى كورسات المستوى 2 المنشورة فقط                                                                                      |
| 🟩  | Explore    | طالب يفتح كورس مستوى آخر برابط مباشر             | 403 `LEVEL_MISMATCH`                                                                                                   |
| 🟩  | التسجيل    | طالب يدخل كود كورس مستواه                        | يظهر في كورساتي، وللمدرس إشعار لحظي + إيميل                                                                            |
| 🟩  | التسجيل    | إدخال الكود مرتين لنفس الكورس                    | لا يتكرر التسجيل ولا الإشعار (`alreadyEnrolled`)                                                                       |
| 🟩  | التقدّم    | إكمال 5 من 10 دروس                               | `progressPercent = 50`                                                                                                 |
| 🟩  | الفيديو    | إغلاق الدرس وإعادة فتحه                          | يستكمل من آخر موضع محفوظ                                                                                               |
| 🟩  | الكويز     | جلب أسئلة الكويز                                 | لا يوجد `isCorrect` في الرد                                                                                            |
| ⬜  | الكويز     | تسليم بعد انتهاء الوقت                           | السيرفر يقبل حتى 30 ثانية بعد `endsAt` ثم يقفل المحاولة؛ التسليم التلقائي من الفرونت (يُجرَّب معه)                     |
| 🟩  | الكويز     | محاولة زائدة على `MaxAttempts`                   | خطأ `ATTEMPTS_EXCEEDED`                                                                                                |
| 🟩  | الكويز     | سؤال متعدد الإجابات باختيار ناقص                 | درجة صفر لذلك السؤال                                                                                                   |
| 🟩  | الشهادة    | إنهاء كل الدروس والنجاح في الكويزات              | تظهر شهادة `Available` مع إشعار                                                                                        |
| 🟩  | الشهادة    | الطالب يضغط استلام                               | تصبح `Claimed`، وللمدرس إشعار وتظهر في صفحة الشهادات                                                                   |
| 🟩  | الشهادة    | التحقق برقمها من صفحة عامة                       | تظهر بيانات الطالب والكورس _(الـ API 🟩؛ الصفحة من الفرونت)_                                                           |
| 🟩  | المذكرات   | طلب مذكرة لكورس غير مسجَّل فيه                   | يُرفض `NOT_ENROLLED`                                                                                                   |
| 🟩  | المذكرات   | طلب ثانٍ لنفس الكورس وهناك طلب معلّق             | يُرفض `NOTE_ALREADY_PENDING`                                                                                           |
| ⬜  | المذكرات   | المدرس يسلّم بملف PDF                            | للطالب إشعار لحظي + إيميل بالمرفق، ويحمّل الملف _(الإشعار والتسليم والتحميل 🟩 بالتكامل؛ إيميل المرفق يُجرَّب يدويًا)_ |
| 🟩  | المذكرات   | طالب آخر يطلب رابط الملف                         | 403                                                                                                                    |
| 🟩  | الشات      | الطالب يرسل رسالة والمدرس متصل                   | تصل فورًا مع إشعار، ويُرسل إيميل بحسب الـ Throttling                                                                   |
| 🟩  | الشات      | المدرس يفتح المحادثة                             | تُعلَّم مقروءة، ويظهر للطالب "مقروء" ويُصفَّر العدّاد                                                                  |
| ⬜  | الشات      | انقطاع الإنترنت ثم عودته                         | يعيد الاتصال تلقائيًا ويجلب الرسائل الفائتة _(من الفرونت)_                                                             |
| ⬜  | الإشعارات  | تعليم الكل كمقروء                                | العدّاد يصبح صفرًا في كل التبويبات المفتوحة _(الحدث `UnreadCountChanged` 🟩؛ التبويبات من الفرونت)_                    |
| ⬜  | الإيميل    | فشل SMTP مؤقت                                    | يُعاد إرساله حتى 5 محاولات ولا يتعطل الطلب الأصلي _(الإرسال الحقيقي 🟩؛ سيناريو الفشل المؤقت لم يُجرَّب)_              |
| ⬜  | الإيميل    | إعادة تشغيل التطبيق وفي الطابور رسائل            | تُرسل بعد الإقلاع _(مبني، لم يُجرَّب)_                                                                                 |
| ⬜  | اللغة      | التبديل بين العربية والإنجليزية                  | تتغير النصوص واتجاه الصفحة (RTL/LTR) دون Refresh _(فرونت)_                                                             |
| ⬜  | الموبايل   | فتح الصفحات على شاشة 375px                       | واجهة متجاوبة بدون Scroll أفقي _(فرونت)_                                                                               |
| ⬜  | الأداء     | قائمة 1000 طالب                                  | ترقيم صفحات والاستجابة أقل من ثانية _(الترقيم مبني؛ لم يُقَس)_                                                         |
| 🟩  | كود الكورس | إنشاء كورس جديد                                  | يُولَّد كود فريد من 8 أحرف تلقائيًا ويظهر للمدرس _(زر النسخ من الفرونت)_                                               |
| 🟩  | كود الكورس | طالب يدخل الكود الصحيح لكورس مستواه              | ينضم ويُفتح له الكورس دائمًا، ويصل المدرس إشعار + إيميل                                                                |
| 🟩  | كود الكورس | نفس الطالب يعود للكورس لاحقًا                    | يفتح مباشرة بدون طلب كود                                                                                               |
| 🟩  | كود الكورس | كود خاطئ 5 مرات متتالية                          | قفل 10 دقائق `ACCESS_CODE_LOCKED`                                                                                      |
| 🟩  | كود الكورس | كود كورس من مستوى آخر                            | يُرفض `LEVEL_MISMATCH`                                                                                                 |
| 🟩  | كود الكورس | المدرس يجدّد الكود                               | القديم لا يعمل للمنضمين الجدد، والمسجَّلون يستمرون بلا تأثر                                                            |
| 🟩  | كود الكورس | فحص كل ردود الـ API للطالب                       | لا يظهر حقل `accessCode` في أي منها _(مراجعة swagger: الحقل في DTOs المدرس فقط)_                                       |
| 🟩  | التقييم    | طالب لم يُنهِ الكورس يحاول التقييم               | يُرفض `REVIEW_NOT_ALLOWED`                                                                                             |
| 🟩  | التقييم    | إنهاء الكورس                                     | يصل الطالب إشعار بطلب التقييم _(النموذج من الفرونت)_                                                                   |
| 🟩  | التقييم    | إرسال تقييم                                      | يُحفظ، ويصل المدرس إشعار لحظي + إيميل، ويظهر في صفحة التقييمات كجديد                                                   |
| 🟩  | التقييم    | تقييم مجهول                                      | المدرس يرى التقييم بدون اسم الطالب في كل الردود                                                                        |
| 🟩  | التقييم    | تقييم ثانٍ لنفس الكورس                           | يُرفض `REVIEW_ALREADY_EXISTS` والتعديل عبر PUT                                                                         |
| 🟩  | التقييم    | اشتراط التقييم قبل الشهادة مفعّل                 | استلام الشهادة بدون تقييم يُرفض `REVIEW_REQUIRED`                                                                      |
| 🟩  | التقييم    | ملخص التقييمات                                   | المتوسط والتوزيع ونسبة التوصية صحيحة ويتغيران بفلتر الكورس                                                             |

### الاختبارات الآلية

- 🟩 **Unit Tests** (xUnit): **263 اختبار** — حساب التقدّم، شروط الإنهاء، تصحيح الكويز بأنواع الأسئلة، قواعد الـ Throttling، كود الكورس، قواعد الشات، وغيرها.
- 🟩 **Integration Tests** (`WebApplicationFactory` + SQL Server محلي، داتابيز `LmsPlatformTestDb` منفصلة): **140 اختبار** — الصلاحيات ومطابقة المستوى والملكية، الانضمام والإنهاء والشهادة، التقييم المجهول، المذكرات، تنظيف الملفات، الإشعارات، تغيير المستوى، حذف الدرس، تقديم الـ Angular (SPA Fallback) والكاش، وأشكال الردود. _(غير مغطّى آليًا: الكويزات، الشات/Hub، إرسال الإيميل الفعلي، تحميل PDF الشهادة؛ كلها اتجرّبت يدويًا)_
- ⬜ **Angular**: اختبارات للـ Guards والـ Interceptors والـ Stores الأساسية (مع الفرونت).

## 17) النشر والاستضافة (MonsterASP.NET — Premium Single)

### 17.1 الاستضافة المختارة

ردّ دعم **MonsterASP.NET** أكد دعم كل متطلبات المشروع على باقات **Premium**، ورشّحوا **Premium Single** (موقع واحد + داتابيز واحدة) كنقطة بداية، وهي مناسبة لأن الـ Angular يُقدَّم من نفس تطبيق الـ API. _(الصفوف ⬜ هنا = مؤكَّدة من الدعم ولم تُتحقَّق بعد على الاستضافة نفسها.)_

|     | المتطلب              | ما أكده الدعم                                                                         |
| --- | -------------------- | ------------------------------------------------------------------------------------- |
| ⬜  | .NET 8               | مدعوم (ASP.NET Core 8)                                                                |
| ⬜  | WebSockets / SignalR | مدعوم، ويستخدم SignalR الـ WebSockets                                                 |
| ⬜  | SQL Server           | إصدار 2025، سعة 2 GB لكل داتابيز (إضافة 2 GB مقابل 1$ شهريًا)                         |
| ⬜  | Angular داخل wwwroot | مدعوم (التطبيق يخدم `index.html` لمسارات Angular فقط عبر `SpaFallback`)               |
| ⬜  | SMTP الصادر          | مسموح بما فيه Gmail على 587، والإرسال الجماعي (Bulk) غير مسموح                        |
| ⬜  | الخدمات الخلفية      | `BackgroundService` مدعوم مع `AlwaysRunning` وPreload؛ قد يحدث Recycling دوري للصيانة |
| ⬜  | التخزين              | 25 GB للموقع (إضافة 25 GB مقابل 1$ شهريًا)                                            |
| ⬜  | SSL والدومين         | SSL مجاني ودومين خاص مدعومان                                                          |
| ⬜  | الذاكرة              | 512 MB RAM للموقع                                                                     |
| ⬜  | الاسترجاع            | ضمان استرجاع كامل خلال 14 يومًا                                                       |

الأسعار والمواصفات تُراجَع من صفحة الأسعار الرسمية قبل الاشتراك: `https://www.monsterasp.net/Pricing/`.

### 17.2 خطوات النشر

1. ⬜ ضبط `appsettings.Production.json` من `appsettings.Production.example.json` (الاتصال بالداتابيز، JWT بمفتاح جديد، SMTP، `PublicBaseUrl` https).
2. ⬜ بناء الواجهة: `ng build --configuration production`.
3. ⬜ نسخ ناتج البناء (`dist/<app>/browser`) إلى `src/LmsPlatform.API/wwwroot` (مع إبقاء مجلد `uploads`).
4. ⬜ نشر الـ API: `dotnet publish src/LmsPlatform.API -c Release -o ./publish`.
5. ⬜ إنشاء الداتابيز من لوحة التحكم (الـ Migrations تُطبَّق تلقائيًا عند الإقلاع، أو عبر سكريبت `dotnet ef migrations script --idempotent -o schema.sql`).
6. ⬜ رفع محتوى `publish` للاستضافة (Web Deploy) **بدون** "Remove additional files at destination" وبدون مسح `App_Data` و`wwwroot/uploads`.
7. ⬜ تفعيل **AlwaysRunning** و**Preload** للموقع من اللوحة.
8. ⬜ ربط الدومين وتفعيل SSL، وتفعيل إعادة التوجيه إلى HTTPS.
9. ⬜ تشغيل قائمة الفحص أدناه (Smoke Tests).

```text
# deploy.ps1 (مختصر)
ng build --configuration production
Remove-Item src/LmsPlatform.API/wwwroot/* -Recurse -Force -Exclude uploads
Copy-Item dist/<app>/browser/* src/LmsPlatform.API/wwwroot -Recurse
dotnet publish src/LmsPlatform.API -c Release -o ./publish
```

### 17.3 إعدادات رفع الملفات

- 🟩 `FormOptions.MultipartBodyLengthLimit` و`Kestrel MaxRequestBodySize` = 30 MB في `Program.cs`.
- 🟩 `web.config` (IIS): WebSocket + `maxAllowedContentLength="31457280"` (الملف موجود في المشروع).

### 17.4 قائمة الفحص بعد النشر (Smoke Tests)

|     | الفحص               | كيف                                      | المتوقع                                                                           |
| --- | ------------------- | ---------------------------------------- | --------------------------------------------------------------------------------- |
| ⬜  | الصفحة الرئيسية     | فتح الدومين                              | تظهر صفحة الدخول بدون أخطاء Console                                               |
| ⬜  | Deep Link           | فتح `/student/explore` مباشرة ثم Refresh | لا يظهر 404                                                                       |
| ⬜  | الدخول              | تسجيل دخول المدرس ثم طالب                | تحويل صحيح حسب الدور                                                              |
| 🟩  | WebSockets          | DevTools ← Network ← WS                  | اتصال `/hubs/app` بحالة 101 وليس LongPolling (اتجرّب محليًا؛ يُعاد على الاستضافة) |
| ⬜  | الشات اللحظي        | نافذتان (مدرس وطالب)                     | الرسالة تصل فورًا بدون Refresh                                                    |
| ⬜  | الإشعار اللحظي      | تسجيل طالب في كورس                       | يصل المدرس إشعار فوري وإيميل                                                      |
| 🟩  | SMTP                | إشعار إيميل حقيقي                        | يصل للـ Gmail خلال دقيقة                                                          |
| ⬜  | الـ Worker بعد خمول | ترك الموقع 30 دقيقة ثم إرسال إشعار       | يصل الإيميل                                                                       |
| ⬜  | رفع الملفات         | رفع PDF بحجم قريب من 20 MB               | ينجح، والتحميل يتطلب صلاحية                                                       |
| ⬜  | الشهادة             | استلام وتحميل PDF                        | عربي سليم وQR يعمل (على الاستضافة: تأكد أن الخطوط اتنسخت مع الـ publish)          |
| 🟩  | الصحة               | `GET /health`                            | `200 Healthy` (يشمل الاتصال بالداتابيز)                                           |
| ⬜  | HSTS                | فحص الـ Headers على الدومين              | يظهر `Strict-Transport-Security`                                                  |
| ⬜  | IP الحقيقي          | الـ Rate Limiting خلف Proxy/Cloudflare   | كل مستخدم له IP مستقل، لا IP واحد للكل                                            |
| ⬜  | `/swagger` و`/dev`  | فتحهما على الإنتاج                       | `404`                                                                             |

### 17.5 المراقبة والنسخ الاحتياطي

- 🟩 Serilog إلى ملفات يومية في `App_Data/logs` مع حذف الأقدم من 30 يومًا.
- 🟩 Endpoint `GET /health` لفحص التطبيق والداتابيز.
- ⬜ نسخ احتياطي دوري للداتابيز من لوحة الاستضافة، ونسخة أسبوعية لمجلد `App_Data` و`uploads` (يدويًا أو بسكريبت).
- ⬜ مراقبة مساحة الداتابيز (2 GB) ومساحة الملفات (25 GB) شهريًا.

## ملحق أ) أمثلة Request / Response

> الأشكال الدقيقة في `docs/swagger.json`. هذه أمثلة توضيحية (محدّثة لتطابق المبني).

### تسجيل الدخول

```text
POST /api/auth/login
{ "userName": "ahmed.ali", "password": "Temp#1234" }

200 OK
{
  "accessToken": "eyJhbGciOi...",
  "refreshToken": "q8Zt1v...",
  "expiresAt": "2026-10-24T12:30:00Z",
  "user": { "id": 12, "fullName": "أحمد علي", "userName": "ahmed.ali", "email": "ahmed@example.com",
            "role": "Student", "levelId": 2, "levelName": "المستوى الثاني",
            "mustChangePassword": true, "avatarUrl": null }
}
```

### إنشاء طالب (المدرس)

```text
POST /api/students
{ "fullName": "أحمد علي", "userName": "ahmed.ali", "email": "ahmed@example.com",
  "phone": "01012345678", "password": "Temp#1234", "levelId": 2, "sendWelcomeEmail": true }

201 Created
{ "id": 12, "fullName": "أحمد علي", "userName": "ahmed.ali", "email": "ahmed@example.com",
  "levelId": 2, "levelName": "المستوى الثاني", "isActive": true, "createdAt": "2026-10-24T10:00:00Z" }
```

### Explore (الطالب)

```text
GET /api/student/explore?search=&page=1&pageSize=12

200 OK
{ "items": [ { "id": 5, "title": "أساسيات الفيزياء", "shortDescription": "...",
               "thumbnailUrl": "/uploads/courses/5.jpg", "levelName": "المستوى الثاني",
               "lessonsCount": 24, "quizzesCount": 3,
               "isEnrolled": true, "progressPercent": 35.5 } ],
  "total": 7, "page": 1, "pageSize": 12 }
```

### محتوى الكورس للتعلّم

```text
GET /api/student/courses/5/learn

200 OK
{ "courseId": 5, "title": "أساسيات الفيزياء", "progressPercent": 35.5, "resumeLessonId": 32,
  "sections": [ {
      "id": 1, "title": "الحركة",
      "lessons": [ { "id": 31, "title": "مقدمة", "lessonType": "Video",
                     "contentUrl": "https://iframe.mediadelivery.net/embed/...", "durationSeconds": 620,
                     "isCompleted": true, "lastPositionSeconds": 0 },
                   { "id": 32, "title": "ملخص", "lessonType": "Pdf",
                     "contentUrl": "/api/student/lessons/32/file", "isCompleted": false } ],
      "quizzes": [ { "id": 4, "title": "اختبار الحركة", "isPassed": false, "attemptsLeft": 2 } ]
  } ],
  "generalQuizzes": [ ] }
```

### بدء الاختبار وتسليمه

```text
POST /api/student/quizzes/4/start
200 OK
{ "attemptId": 88, "startedAt": "2026-10-24T11:00:00Z", "endsAt": "2026-10-24T11:20:00Z",
  "questions": [ { "id": 10, "text": "ما هي وحدة القوة؟", "questionType": "SingleChoice",
                   "points": 1, "imageUrl": null,
                   "options": [ { "id": 40, "text": "نيوتن" }, { "id": 41, "text": "جول" } ] } ] }

POST /api/student/attempts/88/submit
{ "answers": [ { "questionId": 10, "optionIds": [40] } ] }
200 OK
{ "attemptId": 88, "score": 8, "totalPoints": 10, "percent": 80, "isPassed": true,
  "courseCompleted": false, "certificateAvailable": false }
```

### تسليم مذكرة (المدرس)

```text
POST /api/teacher/notes/17/deliver      Content-Type: multipart/form-data
  files = note-physics.pdf        (حتى 5 ملفات)
  reply = "تفضل المذكرة، بالتوفيق"

200 OK
{ "id": 17, "status": "Delivered", "processedAt": "2026-10-24T13:00:00Z",
  "files": [ { "id": 3, "fileName": "note-physics.pdf", "sizeBytes": 1048576 } ] }
```

### الشات والإشعارات (SignalR)

```text
// العميل
const msg = await connection.invoke("SendMessage", 15, "السلام عليكم يا أستاذ");   // يرجّع الرسالة
connection.on("ReceiveMessage", m => chatStore.add(m));
connection.on("ReceiveNotification", n => notificationStore.add(n));

// الإشعار المستلَم
{ "id": 5521, "type": "StudentEnrolled", "title": "تسجيل جديد",
  "body": "أحمد علي سجّل في كورس أساسيات الفيزياء",
  "actionUrl": "/teacher/courses/5?tab=students", "isRead": false,
  "createdAt": "2026-10-24T11:00:00Z" }
```

### الانضمام لكورس بالكود

```text
POST /api/student/courses/5/enroll
{ "accessCode": "K7M2-9QXP" }

200 OK
{ "enrollmentId": 301, "courseId": 5, "alreadyEnrolled": false }

// كود خاطئ
400 Bad Request
{ "title": "...", "status": 400, "code": "INVALID_ACCESS_CODE", "attemptsLeft": 3 }

// قفل مؤقت
429 Too Many Requests
{ "status": 429, "code": "ACCESS_CODE_LOCKED", "retryAfterSeconds": 540 }
```

### خطأ تحقق

```text
400 Bad Request
{ "title": "...", "status": 400, "code": "VALIDATION_ERROR",
  "errors": { "userName": [ "اسم المستخدم مستخدم بالفعل" ] },
  "traceId": "00-9f2c..." }
```

## ملحق ب) سكريبت قاعدة البيانات (T-SQL)

- 🟩 المرجع التنفيذي هو **EF Core Migrations** (`src/LmsPlatform.Infrastructure/Migrations`)، وهي تُطبَّق تلقائيًا عند إقلاع التطبيق.
- ⬜ توليد سكريبت الـ Migrations للاستضافة (عند الحاجة): `dotnet ef migrations script --idempotent -p src/LmsPlatform.Infrastructure -s src/LmsPlatform.API -o schema.sql`
- ملاحظة: سكريبت الـ DDL الكامل الذي كان في النسخة السابقة من هذا الملف حُذف هنا اختصارًا، لأن الـ Migrations هي المصدر الفعلي والأصدق. (النسخة السابقة محفوظة عندك لو أردته للمراجعة.)

---

_نهاية المرجع._
