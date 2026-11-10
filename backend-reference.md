# مرجع الباك إند — منصة الكورسات التعليمية (LmsPlatform)

> **ASP.NET Core 8 Web API + EF Core + SQL Server + SignalR + JWT** — Clean Architecture
> هذا الملف مرجع التنفيذ للباك إند، وهو مطابق لوثيقة `teacher-platform-spec.pdf` (الإصدار 1.2).
> **آخر تحديث: 2026-10-27** — المراحل 1 و2 و4 و5 و6 و7 مكتملة (والمرحلة 3 شبه مكتملة)، والمرحلة 8 جارية: 8.1 إلى 8.6 تمّت، والباقي 8.7 النشر بعد الفرونت.

## طريقة الاستخدام

- كل عنصر عليه مربع أبيض ⬜ = **لم يكتمل بعد**.
- عند الانتهاء من العنصر استبدل المربع الأبيض بمربع أخضر 🟩.
- للعد السريع: ابحث في الملف عن `⬜` وسيظهر لك عدد المتبقي، وعن `🟩` لعدد المنجز (في VS Code: `Ctrl+F`).
- شجرة الملفات (القسم 1) تتبع **إنشاء الملفات**، وباقي الأقسام تتبع **السلوك**: الـ Endpoints والقواعد والتحقق والاختبارات والنشر.

---

## 1) هيكل المشروع (Structure)

```text
LmsPlatform/
├── 🟩 LmsPlatform.sln
├── 🟩 .gitignore
├── 🟩 README.md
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
│   ├── ⬜ LmsPlatform.Application/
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
│   │   │       └── ⬜ MappingConfig.cs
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
│   │   │   ├── ⬜ SendMessageRequestValidator.cs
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
│   │   └── 🟩 DependencyInjection.cs
│   ├── ⬜ LmsPlatform.Infrastructure/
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
│   │   │   └── 🟩 CertificatePdfGenerator.cs
│   │   ├── Background/
│   │   │   └── 🟩 EmailOutboxWorker.cs
│   │   ├── EmailTemplates/
│   │   │   ├── 🟩 _layout.html
│   │   │   ├── 🟩 StudentEnrolled.html
│   │   │   ├── 🟩 ChatToTeacher.html
│   │   │   ├── 🟩 ChatToStudent.html
│   │   │   ├── 🟩 NoteRequested.html
│   │   │   ├── 🟩 NoteDelivered.html
│   │   │   ├── 🟩 NoteRejected.html
│   │   │   ├── 🟩 CertificateAvailable.html
│   │   │   ├── 🟩 CertificateClaimed.html
│   │   │   ├── 🟩 WelcomeStudent.html
│   │   │   ├── 🟩 ReviewRequested.html
│   │   │   └── 🟩 ReviewSubmitted.html
│   │   ├── Assets/
│   │   │   ├── Fonts/
│   │   │   │   ├── 🟩 Cairo-Regular.ttf
│   │   │   │   └── 🟩 Cairo-Bold.ttf
│   │   │   └── 🟩 CertificateTemplate.cs   # تصميم الشهادة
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
│       │   └── ⬜ UserIdProvider.cs
│       ├── Middleware/
│       │   └── 🟩 ExceptionHandlingMiddleware.cs
│       ├── Services/
│       │   └── 🟩 CurrentUser.cs
│       ├── Extensions/
│       │   ├── 🟩 JwtExtensions.cs   # JWT + SignalR access_token
│       │   ├── 🟩 RateLimitingExtensions.cs
│       │   ├── 🟩 SwaggerExtensions.cs
│       │   └── 🟩 WebApplicationExtensions.cs   # migrate + seed + static files + fallback
│       ├── wwwroot/   # build الـ Angular + uploads/ العام
│       ├── App_Data/   # ملفات خاصة + logs (لا تُرفع على Git)
│       ├── ⬜ appsettings.json
│       ├── 🟩 appsettings.Development.json
│       ├── ⬜ appsettings.Production.json   # على السيرفر فقط
│       └── 🟩 Program.cs
└── tests/
    ├── ⬜ LmsPlatform.Tests.Unit/
    │   ├── 🟩 ProgressCalculationTests.cs
    │   ├── 🟩 QuizGradingTests.cs
    │   ├── 🟩 CourseCodeTests.cs
    │   ├── ⬜ CertificateEligibilityTests.cs
    │   └── ⬜ EmailThrottleTests.cs
    └── 🟩 LmsPlatform.Tests.Integration/
        ├── 🟩 AuthorizationTests.cs
        ├── 🟩 LevelAccessTests.cs
        ├── 🟩 EnrollmentFlowTests.cs
        ├── 🟩 ReviewFlowTests.cs
        └── 🟩 NotesFlowTests.cs
```

## 2) مراحل تنفيذ الباك إند

- 🟩 **1. الأساس** — الـ Solution والطبقات، Entities، `AppDbContext` والـ Configurations، أول Migration، Seed للمدرس والمستويات
- 🟩 **2. المصادقة والطلاب** — Auth (JWT + Refresh)، Levels، Students _(مكتملة؛ مؤجّل: Rate Limiting للمرحلة 8، إيميل الترحيب للمرحلة 7)_
- ⬜ **3. الكورسات** — Courses، Sections، Lessons، رفع الملفات، كود الدخول، Explore والانضمام بالكود _(جارية: اكتمل الكود والـ CRUD والرفع وتجربة الطالب؛ الباقي: تجربة alreadyEnrolled وLEVEL_MISMATCH وإلغاء النشر، إشعار المدرس (مرحلة 6/7)، روابط Bunny الموقّعة)_
- 🟩 **4. التعلّم والتقدّم** — Progress، قواعد الإنهاء _(مكتملة واتجرّبت: learn وcomplete وposition وhome وشروط الإنهاء)_
- 🟩 **5. الاختبارات والشهادات** — Quizzes وAttempts وتصحيحها، Certificates وتوليد PDF، Reviews _(مكتملة ما عدا الإشعارات)_
- 🟩 **6. الوقت الفعلي** — `AppHub`، الشات، الإشعارات _(مكتملة واتجرّبت لحظيًا؛ إشعارات الإنهاء والشهادة والتقييم لم تُجرَّب يدويًا؛ الإيميل في مرحلة 7)_
- 🟩 **7. الإيميلات والمذكرات** — `EmailOutbox` والـ Worker والقوالب، Notes _(مكتملة؛ المذكرات مبنية وعليها اختبارات وحدة وتحتاج تجربة يدوية)_
- ⬜ **8. لوحة التحكم والتجهيز** — Dashboard، Rate Limiting، Logging، اختبارات _(جارية: تمّت 8.1 إلى 8.6 (التجهيز قبل الفرونت: تقديم الـ Angular وREADME و138 اختبار تكامل وتصدير `docs/swagger.json` و`docs/routes.md` (102 مسار) و`FRONTEND_GUIDE.md` و`proxy.conf.json`)؛ الباقي 8.7 النشر على MonsterASP بعد الفرونت (نفس الموقع فمفيش CORS) + فحوصات ما بعد النشر وCSP وتوقيع روابط Bunny وترخيص QuestPDF)_
- ⬜ **9. النشر** — إعداد الاستضافة وSQL Server وSMTP وSSL، ديبلوي (Angular داخل wwwroot)

## 3) قرارات معمارية وقواعد عامة

- 🟩 **الاعتماديات:** `Domain` بلا اعتماديات ← `Application` يعتمد على `Domain` فقط (يستخدم `IAppDbContext` بدل الاعتماد على Infrastructure) ← `Infrastructure` و`API` يعتمدان على `Application`.
- 🟩 **لا Repositories:** الخدمات تستعلم عن `IAppDbContext` مباشرة (`AsNoTracking` للقراءة، و`Select` إلى DTO) لتبسيط الكود وتخفيف الذاكرة (512 MB).
- 🟩 **الـ Push اللحظي:** الخدمات تنادي `IRealtimeNotifier` (واجهة في Application) وتنفيذها `SignalRRealtimeNotifier` في طبقة API لأنه يحتاج `IHubContext<AppHub>`.
- 🟩 **القفل المؤقت** لمحاولات الدخول الخاطئة ومحاولات كود الكورس يُخزَّن في `IMemoryCache` (لا يوجد جدول له)، فيُصفَّر عند Recycle؛ لذلك يوجد أيضًا `Rate Limiting` كحماية إضافية.
- 🟩 **الإيميلات** لا تُرسل داخل الـ Request؛ تُكتب في `EmailOutbox` ثم `EmailOutboxWorker` يرسلها (حتى 5 محاولات).
- ⬜ **الملفات الخاصة** (دروس PDF، مرفقات الشات، المذكرات، الشهادات) تُحفظ في `App_Data/private` وتُقدَّم فقط عبر Endpoints تتحقق من الصلاحية والملكية.
- 🟩 **Soft Delete** عبر `IsDeleted` مع Global Query Filter على `Users` و`Courses`.
- 🟩 **الـ Enums** تُخزَّن `tinyint` (`HasConversion<byte>()`) وتُرسل في الـ JSON كنصوص.
- ⬜ **كل Endpoint** يتحقق من الدور **ومن ملكية المورد** (الطالب لا يرى محاولة أو ملف أو تسجيل غيره).
- 🟩 **الأخطاء** تمر عبر `ExceptionHandlingMiddleware` وتخرج `ProblemDetails` مع `code` ثابت من `ErrorCodes`.

## 4) الحزم (NuGet) و`Program.cs`

|     | الحزمة                                               | الاستخدام                             |
| --- | ---------------------------------------------------- | ------------------------------------- |
| 🟩  | `Microsoft.EntityFrameworkCore.SqlServer` + `.Tools` | الاتصال بـ SQL Server والـ Migrations |
| 🟩  | `Microsoft.AspNetCore.Authentication.JwtBearer`      | المصادقة بـ JWT (تشمل SignalR)        |
| 🟩  | `FluentValidation.AspNetCore`                        | التحقق من المدخلات                    |
| 🟩  | `Mapster` أو `AutoMapper`                            | التحويل بين Entities و DTOs           |
| 🟩  | `MailKit`                                            | إرسال الإيميلات عبر SMTP              |
| 🟩  | `Serilog.AspNetCore`                                 | السجلات (Logging) في ملفات            |
| 🟩  | `QuestPDF`                                           | توليد الشهادة PDF على السيرفر         |
| 🟩  | `Swashbuckle.AspNetCore`                             | توثيق وتجربة الـ API (Swagger)        |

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
app.UseDefaultFiles(); app.UseStaticFiles();
app.UseAuthentication(); app.UseAuthorization();
app.MapControllers();
app.MapHub<AppHub>("/hubs/app");
app.MapFallbackToFile("index.html");
```

- 🟩 ضبط `Program.cs` (DI للطبقات، JWT + SignalR، Authorization Policies، Rate Limiting، Serilog، Swagger، `MapFallbackToFile`).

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

#### ⬜ `IAppDbContext` — Application/Interfaces

- 🟩 `DbSet<T>` لكل الـ 21 Entity
- 🟩 `SaveChangesAsync(ct)`
- ⬜ `BeginTransactionAsync(ct)` للعمليات الحساسة (الانضمام، تسليم الكويز، استلام الشهادة)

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
- 🟩 `CreateAsync(request)` (يفحص `USERNAME_TAKEN` ويرسل ترحيب اختياري) _(الترحيب بالإيميل مؤجّل للمرحلة 7)_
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

#### ⬜ `ILessonService` — Application

- 🟩 `CreateAsync(sectionId, request)`
- 🟩 `UpdateAsync(id, request)`
- ⬜ `DeleteAsync(id)` (ثم إعادة حساب التقدّم)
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
- 🟩 `PublishAsync(id)` (سؤال واحد على الأقل + إجابة صحيحة لكل سؤال)
- 🟩 `AddQuestionAsync(quizId, request)`
- 🟩 `UpdateQuestionAsync(id, request)`
- 🟩 `DeleteQuestionAsync(id)`
- 🟩 `ReorderQuestionsAsync(quizId, items)`
- 🟩 `GetAttemptsAsync(quizId)` + الملخص

#### 🟩 `IQuizAttemptService` — Application

- 🟩 `GetForStudentAsync(studentId, quizId)` (بدون `isCorrect`)
- 🟩 `StartAsync(studentId, quizId)` (`ATTEMPTS_EXCEEDED`)
- 🟩 `SubmitAsync(studentId, attemptId, answers)` (تصحيح + تسليم تلقائي عند انتهاء الوقت + `EvaluateCompletionAsync`)
- 🟩 `GetResultAsync(studentId, attemptId)`

#### 🟩 `IReviewService` — Application

- 🟩 `GetMineAsync(studentId, courseId)` + `canReview`
- 🟩 `CreateAsync(studentId, courseId, request)` (`REVIEW_NOT_ALLOWED` / `REVIEW_ALREADY_EXISTS` + إشعار وإيميل للمدرس) _(إشعار المدرس مؤجّل)_
- 🟩 `UpdateAsync(studentId, courseId, request)`
- 🟩 `GetPendingAsync(studentId)`
- 🟩 `SearchAsync(ReviewFilter)` (المجهول بدون بيانات الطالب)
- 🟩 `GetSummaryAsync(courseId?, from?, to?)`
- 🟩 `MarkSeenAsync(id)` / `MarkAllSeenAsync(courseId?)`

#### 🟩 `ICertificateService` — Application

- 🟩 `IssueIfEligibleAsync(enrollmentId)`
- 🟩 `GetMineAsync(studentId)`
- 🟩 `ClaimAsync(studentId, id)` (`REVIEW_REQUIRED` + إشعار المدرس) _(إشعار المدرس مؤجّل)_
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
- 🟩 `DeliverAsync(id, files, reply)` (حفظ الملفات + إشعار + إيميل بالمرفقات) _(مبني وعليه اختبارات وحدة؛ لم يُجرَّب يدويًا)_
- 🟩 `RejectAsync(id, reply)`

#### 🟩 `IChatService` — Application

- 🟩 `GetConversationsAsync()` (المدرس)
- 🟩 `StartWithAsync(studentId)`
- 🟩 `GetMyConversationAsync()` (الطالب)
- 🟩 `GetMessagesAsync(conversationId, beforeId, take)`
- 🟩 `SendAsync(conversationId, content, attachment?)` (حفظ + عدّادات + Push + إشعار + إيميل بـ Throttling) _(Throttling إيميل الشات لم يُنجز بعد)_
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
- ⬜ عند تغيير مستوى طالب: يرى كورسات المستوى الجديد في Explore، وتبقى كورساته المسجَّل فيها متاحة في My Courses.
- 🟩 لا يُحذف مستوى مرتبط بطلاب أو كورسات (يُعطَّل بدلًا من ذلك).

### الكورسات والتسجيل

- 🟩 الكورس غير المنشور لا يظهر للطلاب مطلقًا، ولا يمكن التسجيل فيه.
- 🟩 الطالب يرى ويسجّل فقط في الكورسات المنشورة التي يطابق `LevelId` الخاص بها مستواه. الفحص يتم **في السيرفر** وليس في الواجهة فقط.
- ⬜ التسجيل مرة واحدة لكل (طالب، كورس)؛ التكرار يعيد التسجيل القائم.
- 🟩 عند الانضمام بالكود ينشأ إشعار للمدرس (موقع + إيميل).
- ⬜ تعديل كورس منشور مسموح، وعند حذف درس تُعاد حسابات نسب التقدّم لاحقًا.

### كود دخول الكورس

- 🟩 عند إنشاء أي كورس يُولَّد له كود من **8 أحرف** عشوائية (أحرف كبيرة وأرقام بدون الرموز الملتبسة `0 O 1 I`) باستخدام `RandomNumberGenerator`، ويُتحقَّق من عدم تكراره. يُعرض بصيغة `XXXX-XXXX`.
- 🟩 الكود **واحد لكل كورس** (وليس لكل طالب)، يسلّمه المدرس للطلاب (مباشرة أو عبر الشات). يراه المدرس فقط، ولا يظهر في أي رد للطالب.
- 🟩 الطالب يكتب الكود **مرة واحدة فقط**؛ عند صحته ينشأ `Enrollment` ويُفتح له الكورس دائمًا بدون كود بعدها.
- 🟩 تُنظَّف المدخلات (إزالة المسافات والشرطة وتحويل لأحرف كبيرة) قبل المقارنة.
- ⬜ الفحوصات بالترتيب: الكورس موجود ← منشور ← من مستوى الطالب (`LEVEL_MISMATCH`) ← الكود صحيح (`INVALID_ACCESS_CODE`). المدرس لا يمكنه الانضمام كطالب.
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
- 🟩 لا تزيد المحاولات على `MaxAttempts`، والمحاولة التي تجاوزت `TimeLimitMinutes` تُسلَّم تلقائيًا.
- 🟩 تُحتسب أعلى نتيجة للطالب عند فحص شرط النجاح.

### المذكرات

- 🟩 الطالب يطلب مذكرة لكورس **مسجَّل فيه فقط**.
- 🟩 لا يُسمح بطلب جديد لنفس الكورس ما دام هناك طلب `Pending`.
- 🟩 عند التسليم يرفع المدرس ملفًا أو أكثر (PDF غالبًا) مع رد اختياري، فتصل للطالب إشعارًا وإيميلًا بالمرفقات ورابط تحميل داخل الموقع. _(مبني وعليه اختبارات وحدة؛ لم يُجرَّب يدويًا)_

### الشات

- ⬜ الطالب يتحدث مع المدرس فقط، ولا يوجد شات بين الطلاب.
- 🟩 عند أول رسالة تُنشأ `Conversation` تلقائيًا.
- 🟩 تُعتبر الرسائل مقروءة عندما يفتح الطرف الآخر المحادثة، وتصفَّر عدّاداته.
- ⬜ لتفادي إغراق الإيميل: إيميل الرسالة يُرسل إذا لم يُرسَل إيميل لنفس المحادثة خلال آخر 10 دقائق ولم يقرأ المستقبِل الرسائل (الفترة قابلة للضبط).

## 9) الـ Endpoints (REST)

> كل المسارات تحت `/api` (ما عدا `/health` و`/hubs/app`). كل ما عدا الدخول والتحقق من الشهادة يحتاج `Authorization: Bearer <token>`. كل مسار فيه `{id}` يتحقق من **ملكية المورد** وليس الدور فقط.

### 9.1 المصادقة Auth

|     | Method | Route                       | الصلاحية  | الوصف / الحقول                                                                                                             |
| --- | ------ | --------------------------- | --------- | -------------------------------------------------------------------------------------------------------------------------- |
| 🟩  | `POST` | `/api/auth/login`           | عام       | body: `userName, password` ← `accessToken, refreshToken, expiresAt, user{id, fullName, role, levelId, mustChangePassword}` |
| 🟩  | `POST` | `/api/auth/refresh`         | عام       | body: `refreshToken` ← توكن جديد (Rotation)                                                                                |
| 🟩  | `POST` | `/api/auth/logout`          | أي مستخدم | سحب الـ Refresh Token الحالي                                                                                               |
| 🟩  | `GET`  | `/api/auth/me`              | أي مستخدم | بيانات المستخدم الحالي                                                                                                     |
| 🟩  | `POST` | `/api/auth/change-password` | أي مستخدم | body: `currentPassword, newPassword` وتُصفّر `MustChangePassword`                                                          |

### 9.2 المستويات Levels

|     | Method   | Route              | الصلاحية  | الوصف / الحقول                       |
| --- | -------- | ------------------ | --------- | ------------------------------------ |
| 🟩  | `GET`    | `/api/levels`      | أي مستخدم | قائمة المستويات النشطة               |
| 🟩  | `POST`   | `/api/levels`      | المدرس    | body: `name, sortOrder`              |
| 🟩  | `PUT`    | `/api/levels/{id}` | المدرس    | تعديل الاسم أو الترتيب أو التفعيل    |
| 🟩  | `DELETE` | `/api/levels/{id}` | المدرس    | يُرفض إن كان مرتبطًا بطلاب أو كورسات |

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
| 🟩  | `GET`    | `/api/courses/{id}/students`               | المدرس   | المسجلون في الكورس + `progressPercent, completedAt, certificateStatus`                                                        |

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

|     | Method | Route                                | الصلاحية | الوصف / الحقول                                                                                                                                                                               |
| --- | ------ | ------------------------------------ | -------- | -------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------- |
| 🟩  | `GET`  | `/api/student/explore`               | الطالب   | query: `search, page` ← كورسات **مستوى الطالب** المنشورة فقط + `isEnrolled, progressPercent`                                                                                                 |
| 🟩  | `GET`  | `/api/student/courses/{id}`          | الطالب   | تفاصيل الكورس وفهرس الأقسام والدروس (عناوين فقط). `403` إن لم يطابق المستوى                                                                                                                  |
| 🟩  | `POST` | `/api/student/courses/{id}/enroll`   | الطالب   | body: `accessCode` ← الانضمام لهذا الكورس بالكود لأول مرة (+ إشعار المدرس) ← `enrollmentId, courseId, alreadyEnrolled`. أخطاء: `INVALID_ACCESS_CODE`, `LEVEL_MISMATCH`, `ACCESS_CODE_LOCKED` |
| 🟩  | `POST` | `/api/student/courses/join`          | الطالب   | body: `accessCode` ← الانضمام بالكود فقط من حقل "انضم بكود" (يحدد السيرفر الكورس من الكود)                                                                                                   |
| 🟩  | `GET`  | `/api/student/my-courses`            | الطالب   | الكورسات المسجَّل فيها مع التقدّم والحالة                                                                                                                                                    |
| 🟩  | `GET`  | `/api/student/courses/{id}/learn`    | الطالب   | محتوى الكورس الكامل مع حالة كل درس (مكتمل/لا) وآخر درس                                                                                                                                       |
| 🟩  | `POST` | `/api/student/lessons/{id}/complete` | الطالب   | تعليم الدرس مكتملًا + إعادة حساب التقدّم + فحص الإنهاء                                                                                                                                       |
| 🟩  | `PUT`  | `/api/student/lessons/{id}/position` | الطالب   | body: `seconds` لحفظ موضع الفيديو                                                                                                                                                            |
| 🟩  | `GET`  | `/api/student/home`                  | الطالب   | ملخص: آخر كورس، تقدّمه، شهادات متاحة، تقييمات معلّقة، غير المقروء                                                                                                                            |
| 🟩  | `GET`  | `/api/student/lessons/{id}/file`     | الطالب   | بثّ ملف PDF الدرس (للمسجَّل في الكورس فقط)                                                                                                                                                   |

### 9.6 الاختبارات Quizzes

#### بناء الاختبار (المدرس)

|     | Method   | Route                                 | الصلاحية | الوصف / الحقول                                                                                                                             |
| --- | -------- | ------------------------------------- | -------- | ------------------------------------------------------------------------------------------------------------------------------------------ |
| 🟩  | `POST`   | `/api/courses/{courseId}/quizzes`     | المدرس   | body: `title, sectionId?, passingPercent, timeLimitMinutes?, maxAttempts?, shuffleQuestions, showCorrectAnswers, isRequiredForCertificate` |
| 🟩  | `GET`    | `/api/quizzes/{id}`                   | المدرس   | الكويز بأسئلته واختياراته مع الإجابات الصحيحة                                                                                              |
| 🟩  | `PUT`    | `/api/quizzes/{id}`                   | المدرس   | تعديل الإعدادات                                                                                                                            |
| 🟩  | `DELETE` | `/api/quizzes/{id}`                   | المدرس   |                                                                                                                                            |
| 🟩  | `PATCH`  | `/api/quizzes/{id}/publish`           | المدرس   | يتطلب سؤالًا واحدًا على الأقل وإجابة صحيحة لكل سؤال                                                                                        |
| 🟩  | `PATCH`  | `/api/quizzes/{id}/unpublish`         | المدرس   | إلغاء نشر الاختبار (مسار مضاف أثناء التنفيذ، يرفع إجمالي المسارات إلى 102)                                                                 |
| 🟩  | `POST`   | `/api/quizzes/{id}/questions`         | المدرس   | body: `text, questionType, points, imageUrl?, explanation?, options[{text, isCorrect}]`                                                    |
| 🟩  | `PUT`    | `/api/questions/{id}`                 | المدرس   | تعديل السؤال واختياراته                                                                                                                    |
| 🟩  | `DELETE` | `/api/questions/{id}`                 | المدرس   |                                                                                                                                            |
| 🟩  | `PUT`    | `/api/quizzes/{id}/questions/reorder` | المدرس   | body: `[{id, sortOrder}]`                                                                                                                  |
| 🟩  | `GET`    | `/api/quizzes/{id}/attempts`          | المدرس   | نتائج الطلاب: `student, attemptNumber, percent, isPassed, submittedAt` + متوسط ونسبة النجاح                                                |

#### حل الاختبار (الطالب)

|     | Method | Route                                      | الصلاحية | الوصف / الحقول                                                                  |
| --- | ------ | ------------------------------------------ | -------- | ------------------------------------------------------------------------------- |
| 🟩  | `GET`  | `/api/student/quizzes/{id}`                | الطالب   | بيانات الكويز (بدون الإجابات) وعدد المحاولات المتبقية وأفضل نتيجة               |
| 🟩  | `POST` | `/api/student/quizzes/{id}/start`          | الطالب   | ينشئ محاولة ويعيد الأسئلة بدون `isCorrect`                                      |
| 🟩  | `POST` | `/api/student/attempts/{attemptId}/submit` | الطالب   | body: `answers[{questionId, optionIds[]}]` ← `percent, isPassed` ويُفحص الإنهاء |
| 🟩  | `GET`  | `/api/student/attempts/{attemptId}`        | الطالب   | نتيجة المحاولة (ومراجعة الإجابات لو `showCorrectAnswers`)                       |

### 9.7 الشهادات Certificates

|     | Method | Route                                     | الصلاحية | الوصف / الحقول                                                                          |
| --- | ------ | ----------------------------------------- | -------- | --------------------------------------------------------------------------------------- |
| 🟩  | `GET`  | `/api/student/certificates`               | الطالب   | شهاداتي: `available` و`claimed`                                                         |
| 🟩  | `POST` | `/api/student/certificates/{id}/claim`    | الطالب   | استلام الشهادة ← `Claimed` + إشعار المدرس                                               |
| 🟩  | `GET`  | `/api/student/certificates/{id}/download` | الطالب   | ملف PDF (للشهادة المستلَمة فقط)                                                         |
| 🟩  | `GET`  | `/api/teacher/certificates`               | المدرس   | query: `courseId, studentId, status, from, to, page` ← من أنهى الكورس ومن استلم الشهادة |
| 🟩  | `GET`  | `/api/certificates/verify/{number}`       | عام      | التحقق من رقم الشهادة: اسم الطالب، الكورس، التاريخ                                      |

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
| 🟩  | `GET`  | `/api/chat/unread-count`                   | أي مستخدم | إجمالي غير المقروء                                       |
| 🟩  | `GET`  | `/api/chat/attachments/{messageId}`        | أي مستخدم | تحميل مرفق رسالة (لطرفي المحادثة فقط)                    |

### 9.10 الإشعارات Notifications

|     | Method   | Route                             | الصلاحية  | الوصف / الحقول                      |
| --- | -------- | --------------------------------- | --------- | ----------------------------------- |
| 🟩  | `GET`    | `/api/notifications`              | أي مستخدم | query: `unreadOnly, page, pageSize` |
| 🟩  | `GET`    | `/api/notifications/unread-count` | أي مستخدم | عدد غير المقروء للجرس               |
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
| 🟩  | `POST`  | `/api/teacher/reviews/seen-all`    | المدرس   | body: `courseId?` تعليم الكل كمقروء                                                                                                                                                                                            |

> إجمالي مسارات الـ REST: **101**.

## 10) الوقت الفعلي (SignalR) — `/hubs/app`

Hub واحد `AppHub` على `/hubs/app` يخدم الشات والإشعارات عبر اتصال WebSocket واحد لكل مستخدم. المصادقة بنفس الـ JWT ويُمرَّر في `?access_token=` عند الاتصال.

### المجموعات (Groups)

- 🟩 عند الاتصال يُضاف المستخدم إلى مجموعة خاصة به `user-{id}` تُستخدم لدفع الإشعارات والرسائل إليه.
- 🟩 لا حاجة لمجموعات للمحادثات لأن كل محادثة بين طرفين معروفين.

### الدوال التي يستدعيها العميل (Client → Server)

|     | الدالة        | المعاملات                | الوظيفة                                                                               |
| --- | ------------- | ------------------------ | ------------------------------------------------------------------------------------- |
| 🟩  | `SendMessage` | conversationId, content  | يحفظ الرسالة، يحدّث العدّادات، يدفعها للطرف الآخر، وينشئ إشعارًا (+ إيميل عند الشروط) |
| 🟩  | `MarkAsRead`  | conversationId           | يعلّم الرسائل مقروءة ويبلّغ المرسِل                                                   |
| 🟩  | `Typing`      | conversationId, isTyping | مؤشر "يكتب الآن" للطرف الآخر                                                          |

### الأحداث التي يستقبلها العميل (Server → Client)

|     | الحدث                 | البيانات                                                  | الاستخدام في Angular                        |
| --- | --------------------- | --------------------------------------------------------- | ------------------------------------------- |
| 🟩  | `ReceiveMessage`      | message{id, conversationId, senderId, content, sentAt}    | يضاف للمحادثة المفتوحة أو يزيد العدّاد      |
| 🟩  | `MessagesRead`        | conversationId, readAt                                    | يحوّل علامة الرسائل إلى "مقروءة"            |
| 🟩  | `UserTyping`          | conversationId, isTyping                                  | يظهر مؤشر الكتابة                           |
| 🟩  | `ReceiveNotification` | notification{id, type, title, body, actionUrl, createdAt} | يضاف لقائمة الجرس ويزيد العدّاد ويظهر Toast |
| 🟩  | `UnreadCountChanged`  | notifications, messages                                   | تحديث شارات الجرس والشات                    |
| 🟩  | `PresenceChanged`     | userId, isOnline                                          | نقطة "متصل" بجانب الطالب                    |

### في Angular

- ⬜ خدمة `RealtimeService` واحدة تدير الاتصال (`HubConnectionBuilder` مع `withAutomaticReconnect`) وتعرض الأحداث كـ **Signals**.
- ⬜ `NotificationStore` و`ChatStore` يخزّنان الحالة في Signals مع `OnPush` فيتحدث الـ UI فورًا بلا Reload.
- ⬜ عند إعادة الاتصال تُجلب الرسائل والإشعارات الفائتة عبر REST.
- ⬜ يُغلق الاتصال عند تسجيل الخروج.

## 11) الإشعارات والإيميلات

### مصفوفة الأحداث

|     | الحدث                          | المستلم | إشعار الموقع | إيميل             | رابط الإشعار         |
| --- | ------------------------------ | ------- | ------------ | ----------------- | -------------------- |
| ⬜  | طالب دخل كورسًا بكوده          | المدرس  | ✔            | ✔                 | صفحة الكورس ← الطلاب |
| ⬜  | طالب أرسل رسالة                | المدرس  | ✔            | ✔ (مع Throttling) | الشات مع الطالب      |
| ⬜  | المدرس رد في الشات             | الطالب  | ✔            | ✔ (مع Throttling) | الشات                |
| ⬜  | طالب طلب مذكرة                 | المدرس  | ✔            | ✔                 | صفحة طلبات المذكرات  |
| ⬜  | المدرس سلّم المذكرة            | الطالب  | ✔            | ✔ + مرفقات        | صفحة مذكراتي         |
| ⬜  | المدرس رفض الطلب               | الطالب  | ✔            | ✔                 | صفحة مذكراتي         |
| 🟩  | الشهادة أصبحت متاحة            | الطالب  | ✔            | اختياري           | صفحة شهاداتي         |
| ⬜  | الطالب أنهى الكورس (طلب تقييم) | الطالب  | ✔            | ✔                 | صفحة تقييم الكورس    |
| ⬜  | الطالب أرسل تقييمًا            | المدرس  | ✔            | ✔                 | صفحة التقييمات       |
| ⬜  | الطالب استلم الشهادة           | المدرس  | ✔            | ✔                 | صفحة الشهادات        |
| 🟩  | إنشاء حساب طالب                | الطالب  | —            | اختياري (ترحيب)   | —                    |

### مسار الحدث

```text
حدث (مثال: طالب دخل كورسًا)  ←  NotificationService
   ├─ 1) حفظ في Notifications  ←  Push عبر SignalR إلى المجموعة user-{id}
   └─ 2) صف في EmailOutbox (Pending) + إشارة في Channel  ←  EmailOutboxWorker  ←  SMTP (Gmail)
```

### طابور الإيميل (Outbox Pattern)

- 🟩 الخدمة لا ترسل الإيميل داخل الـ Request؛ تكتب صفًا في `EmailOutbox` وتدفع إشارة في `Channel<EmailJob>`.
- 🟩 `EmailOutboxWorker` (BackgroundService) يقرأ من الـ Channel، ويقرأ الصفوف `Pending` عند بدء التشغيل حتى لا يضيع شيء بعد إعادة التشغيل.
- 🟩 الإرسال عبر `MailKit` إلى Gmail SMTP (`smtp.gmail.com:587` STARTTLS) باستخدام **App Password** وليس كلمة مرور الحساب.
- 🟩 عند الفشل: إعادة محاولة بتأخير متزايد حتى 5 محاولات، ثم `Failed` مع حفظ الخطأ.
- 🟩 قوالب الإيميل HTML عربية/إنجليزية حسب لغة المستلم، وتحتوي زرًا يفتح الصفحة المناسبة في الموقع.

### قوالب الإيميل والشهادة

#### 17.1 قوالب الإيميل

كل القوالب HTML بتخطيط موحد (رأس باسم المنصة، نص، زر يفتح الصفحة، تذييل) باتجاه RTL وCSS مضمَّن داخل العناصر، مع نسخة نصية بديلة. المتغيرات بين أقواس.

|     | القالب                 | المستلم | العنوان                                | المتغيرات                                   | الزر           |
| --- | ---------------------- | ------- | -------------------------------------- | ------------------------------------------- | -------------- |
| ⬜  | `StudentEnrolled`      | المدرس  | تسجيل جديد: {student} في {course}      | student, course, time                       | فتح الكورس     |
| ⬜  | `ChatToTeacher`        | المدرس  | رسالة جديدة من {student}               | student, preview                            | فتح المحادثة   |
| ⬜  | `ChatToStudent`        | الطالب  | رد جديد من المدرس                      | preview                                     | فتح المحادثة   |
| 🟩  | `NoteRequested`        | المدرس  | طلب مذكرة جديد من {student}            | student, course, message                    | فتح الطلبات    |
| 🟩  | `NoteDelivered`        | الطالب  | تم تسليم مذكرة {course}                | course, reply (+ ملفات مرفقة)               | تحميل المذكرة  |
| 🟩  | `NoteRejected`         | الطالب  | بخصوص طلب مذكرة {course}               | course, reply                               | فتح مذكراتي    |
| ⬜  | `CertificateAvailable` | الطالب  | مبروك! شهادتك جاهزة                    | course                                      | استلام الشهادة |
| ⬜  | `CertificateClaimed`   | المدرس  | {student} أنهى {course} واستلم الشهادة | student, course, number                     | فتح الشهادات   |
| ⬜  | `ReviewRequested`      | الطالب  | شاركنا رأيك في كورس {course}           | course                                      | تقييم الكورس   |
| ⬜  | `ReviewSubmitted`      | المدرس  | تقييم جديد على {course} ({rating}/5)   | course, rating, student أو "مجهول", preview | فتح التقييمات  |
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
| 🟩  | التوليد     | `QuestPDF` مع تضمين خط **Cairo** داخل المشروع لضمان العربية الصحيحة. تُولَّد عند كل تحميل بدون Cache (قرار نهائي)، ولا تُحفظ نسخة على القرص.                                                     |
| 🟩  | الهوية      | ألوان وشعار المدرس يُضبطان في ملف قالب واحد؛ لو العميل لديه تصميم خاص يُستبدل القالب فقط.                                                                                                        |

## 12) قواعد التحقق (Validation) والملفات

تُنفَّذ بـ FluentValidation في السيرفر، وتُكرَّر في الواجهة (Reactive Forms) لتحسين التجربة فقط، والسيرفر هو المرجع.

### الحقول

|     | الكيان / الحقل                             | القاعدة                                                                                          |
| --- | ------------------------------------------ | ------------------------------------------------------------------------------------------------ |
| 🟩  | الطالب: `fullName`                         | مطلوب، من 2 إلى 150 حرفًا                                                                        |
| 🟩  | الطالب: `userName`                         | مطلوب، 3–50، حروف إنجليزية وأرقام و`. _ -` فقط، فريد (غير حساس لحالة الأحرف)، يُخزَّن lower-case |
| 🟩  | الطالب: `email`                            | مطلوب، صيغة صحيحة، حتى 256                                                                       |
| 🟩  | الطالب: `phone`                            | اختياري، أرقام و`+` فقط، من 7 إلى 20                                                             |
| 🟩  | `password`                                 | 8 أحرف على الأقل، تحتوي حرفًا ورقمًا، حتى 64                                                     |
| 🟩  | `levelId`                                  | يجب أن يكون موجودًا ونشطًا                                                                       |
| 🟩  | المستوى: `name`                            | مطلوب، حتى 100، فريد                                                                             |
| 🟩  | الكورس: `title`                            | مطلوب، 3–200                                                                                     |
| 🟩  | الكورس: `shortDescription`                 | حتى 500                                                                                          |
| 🟩  | القسم / الدرس: `title`                     | مطلوب، حتى 200                                                                                   |
| 🟩  | الدرس (Video)                              | `contentUrl` رابط https صحيح                                                                     |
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
| ⬜  | رد المدرس: `reply`                         | حتى 1000                                                                                         |
| 🟩  | كود الدخول: `accessCode`                   | مطلوب، يُنظَّف (trim + أحرف كبيرة + إزالة `-` والمسافات)، 8 أحرف من الأبجدية المسموحة            |
| 🟩  | التقييم: `rating`                          | مطلوب، عدد صحيح من 1 إلى 5                                                                       |
| 🟩  | `contentRating` / `explanationRating`      | اختياري، من 1 إلى 5                                                                              |
| 🟩  | `likedText` / `improveText`                | اختياري، حتى 2000 حرف لكل حقل (تُنظَّف من الـ HTML)                                              |
| 🟩  | `wouldRecommend` / `isAnonymous`           | منطقيان، الافتراضي `isAnonymous = false`                                                         |

### الملفات المسموحة

|     | الاستخدام                    | الأنواع                        | الحد الأقصى          | مكان الحفظ                            |
| --- | ---------------------------- | ------------------------------ | -------------------- | ------------------------------------- | -------------------------------- |
| 🟩  | غلاف الكورس / الصورة الشخصية | jpg, png, webp                 | 2 MB / 1 MB          | `wwwroot/uploads` (عام)               |
| 🟩  | ملف درس PDF                  | pdf                            | 20 MB                | `App_Data/private/lessons` (خاص)      |
| 🟩  | مرفق الشات                   | jpg, png, webp, pdf            | 10 MB                | `App_Data/private/chat` (خاص)         |
| 🟩  | ملفات المذكرات               | pdf, docx, pptx, zip, jpg, png | 25 MB للملف، 5 ملفات | `App_Data/private/notes` (خاص)        |
| —   | الشهادات المولَّدة           | pdf                            | —                    | `App_Data/private/certificates` (خاص) | _(غير مستخدم: الشهادة لا تُحفظ)_ |

يُتحقق من **الامتداد والـ ContentType والـ Magic Bytes**، وتُسمّى الملفات بـ GUID ويُحفظ الاسم الأصلي في الداتابيز فقط.

## 13) معايير الـ API وأكواد الأخطاء

### 13.1 الاتفاقيات العامة

|     | البند         | القاعدة                                                                                                           |
| --- | ------------- | ----------------------------------------------------------------------------------------------------------------- |
| ⬜  | صيغة البيانات | JSON بأسماء `camelCase`، والـ Enums تُرسل كنصوص (مثل `"Video"`, `"Student"`) عبر `JsonStringEnumConverter`.       |
| 🟩  | التواريخ      | ISO 8601 بتوقيت UTC مثل `2026-10-24T12:30:00Z`، وتُحوَّل لتوقيت المستخدم في الواجهة.                              |
| ⬜  | الترقيم       | query: `page` (يبدأ من 1) و`pageSize` (الافتراضي 20 والحد الأقصى 100). الرد: `{ items, total, page, pageSize }`.  |
| ⬜  | النجاح        | `200` للجلب والتعديل، `201` للإنشاء مع `Location`، `204` للحذف بدون محتوى.                                        |
| 🟩  | الأخطاء       | `ProblemDetails` مع حقل إضافي `code` (نص ثابت للترجمة) و`traceId`، وللتحقق حقل `errors` (اسم الحقل ← رسائل).      |
| ⬜  | رفع الملفات   | `multipart/form-data`. حجم زائد ← `413`، نوع غير مسموح ← `415`.                                                   |
| ⬜  | التزامن       | العمليات الحساسة (التسجيل، تسليم الكويز، استلام الشهادة) تُنفَّذ داخل Transaction وبتحقق من التكرار (Idempotent). |

### 13.2 أكواد الأخطاء (code)

|     | الكود                                      | HTTP      | المعنى                                                            |
| --- | ------------------------------------------ | --------- | ----------------------------------------------------------------- |
| 🟩  | `VALIDATION_ERROR`                         | 400       | مدخلات غير صالحة (التفاصيل في `errors`)                           |
| 🟩  | `INVALID_CREDENTIALS`                      | 401       | اسم المستخدم أو كلمة المرور خطأ (رسالة موحّدة لا تكشف أيهما)      |
| 🟩  | `ACCOUNT_DISABLED`                         | 403       | الحساب معطّل                                                      |
| 🟩  | `ACCOUNT_LOCKED`                           | 403       | قُفل مؤقتًا بعد محاولات فاشلة                                     |
| 🟩  | `FORBIDDEN`                                | 403       | لا يملك الصلاحية أو المورد ليس له                                 |
| 🟩  | `LEVEL_MISMATCH`                           | 403       | الكورس ليس من مستوى الطالب                                        |
| 🟩  | `COURSE_NOT_PUBLISHED`                     | 409       | الكورس غير منشور                                                  |
| 🟩  | `NOT_ENROLLED`                             | 403       | الطالب غير مسجَّل في الكورس                                       |
| 🟩  | `USERNAME_TAKEN`                           | 409       | اسم المستخدم مستخدم بالفعل                                        |
| 🟩  | `LEVEL_IN_USE`                             | 409       | المستوى مرتبط بطلاب أو كورسات                                     |
| 🟩  | `ATTEMPTS_EXCEEDED`                        | 409       | تجاوز عدد المحاولات المسموح                                       |
| 🟩  | `ATTEMPT_ALREADY_SUBMITTED`                | 409       | المحاولة سُلّمت من قبل                                            |
| 🟩  | `QUIZ_HAS_ATTEMPTS`                        | 409       | لا يمكن حذف كويز عليه محاولات                                     |
| 🟩  | `NOTE_ALREADY_PENDING`                     | 409       | يوجد طلب مذكرة معلّق لنفس الكورس                                  |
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

|     | المجال             | الإجراء                                                                                                                                                                       |
| --- | ------------------ | ----------------------------------------------------------------------------------------------------------------------------------------------------------------------------- | ----------------------------- |
| 🟩  | كلمات المرور       | تخزين Hash بـ `PasswordHasher` (PBKDF2)، حد أدنى 8 أحرف، إجبار تغييرها في أول دخول، إعادة التعيين من المدرس فقط.                                                              |
| 🟩  | الجلسات            | Access Token قصير (15–30 دقيقة) + Refresh Token بـ Rotation يُخزَّن Hash منه، وسحبها عند التعطيل أو تغيير كلمة المرور.                                                        |
| 🟩  | محاولات الدخول     | قفل مؤقت بعد 5 محاولات فاشلة + `Rate Limiting` على `/auth/login`.                                                                                                             |
| 🟩  | كود الكورس         | 8 أحرف عشوائية (`RandomNumberGenerator`)، حد 5 محاولات خاطئة/10 دقائق لكل طالب + `Rate Limiting` على مسارات الانضمام، لا يظهر في أي رد للطالب، ولا يُسجَّل كاملًا في السجلات. |
| 🟩  | التقييم المجهول    | السيرفر لا يُرجع اسم الطالب أو معرّفه للمدرس لو `isAnonymous`، ولا يمكن استنتاجه من أي Endpoint آخر في نفس الرد.                                                              |
| ⬜  | الصلاحيات          | Policies (`TeacherOnly`, `StudentOnly`) + فحص **ملكية المورد** والمستوى داخل الخدمات.                                                                                         |
| ⬜  | السيرفر هو الحَكَم | فلترة الكورسات بالمستوى، حساب درجات الاختبار، وحالة الشهادة كلها في السيرفر، ولا يُعتمد على الواجهة.                                                                          |
| 🟩  | رفع الملفات        | فحص الامتداد والحجم والـ ContentType، تسمية عشوائية، حفظ ملفات المذكرات والمرفقات **خارج** `wwwroot` وتقديمها عبر Endpoint يتحقق من الصلاحية.                                 |
| 🟩  | SignalR            | JWT إجباري على الـ Hub، والتحقق من أن المرسِل طرف في المحادثة قبل الإرسال، وحد أقصى لطول الرسالة ومعدلها.                                                                     |
| ⬜  | XSS / الحقن        | EF Core Parameterized Queries، و Angular يهرب المخرجات افتراضيًا، وتنظيف HTML لدروس النص.                                                                                     |
| 🟩  | النقل              | HTTPS إجباري + HSTS + Security Headers.                                                                                                                                       | _(HSTS يُتأكد منه بعد النشر)_ |
| 🟩  | السجلات            | Serilog، ولا تُسجَّل كلمات المرور أو التوكنات، وتُتتبَّع أخطاء الإيميل.                                                                                                       |
| ⬜  | النسخ الاحتياطي    | Backup دوري لقاعدة البيانات ومجلد الملفات.                                                                                                                                    |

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
| ⬜  | بيانات تجريبية       | في بيئة `Development` فقط: كورس وطالب تجريبيان لتسريع الاختبار. لا تُنفَّذ أبدًا في Production.              |

### 15.3 بيئة التطوير المحلية

```bash
# الباك إند
dotnet ef migrations add Initial -p src/LmsPlatform.Infrastructure -s src/LmsPlatform.API
dotnet ef database update          -p src/LmsPlatform.Infrastructure -s src/LmsPlatform.API
dotnet run --project src/LmsPlatform.API

# الفرونت إند
ng serve --proxy-config proxy.conf.json
```

```json
// proxy.conf.json
{
  "/api": { "target": "https://localhost:5001", "secure": false },
  "/hubs": { "target": "https://localhost:5001", "secure": false, "ws": true },
  "/uploads": { "target": "https://localhost:5001", "secure": false }
}
```

الداتابيز المحلية: SQL Server Express أو LocalDB. في الإنتاج الدومين واحد فلا حاجة لـ CORS، وفي التطوير الـ Proxy يجعل كل شيء على نفس الأصل.

- ⬜ الأسرار (`Jwt:Key` وكلمات المرور) خارج Git: `dotnet user-secrets` محليًا ومتغيرات البيئة / `appsettings.Production.json` على السيرفر.

## 16) الاختبارات ومعايير القبول

|     | الوحدة     | السيناريو                                        | النتيجة المتوقعة                                                                   |
| --- | ---------- | ------------------------------------------------ | ---------------------------------------------------------------------------------- |
| ⬜  | الدخول     | الطالب يدخل ببيانات صحيحة                        | يُحوَّل إلى Explore، وإن كان `mustChangePassword` يُحوَّل لتغيير كلمة المرور أولًا |
| ⬜  | الدخول     | بيانات خاطئة 5 مرات                              | رسالة موحّدة ثم قفل مؤقت `ACCOUNT_LOCKED`                                          |
| ⬜  | الدخول     | حساب معطّل                                       | يُرفض بـ `ACCOUNT_DISABLED` وتُسحب جلساته                                          |
| ⬜  | الصلاحيات  | الطالب يفتح مسار `/teacher/*` أو `/api/students` | 403 / تحويل إلى `/403`                                                             |
| ⬜  | الطلاب     | المدرس ينشئ طالبًا بمستوى 2                      | يظهر في القائمة ويستطيع الدخول                                                     |
| ⬜  | الطلاب     | اسم مستخدم مكرر                                  | خطأ `USERNAME_TAKEN` في الحقل نفسه                                                 |
| ⬜  | المستويات  | حذف مستوى مرتبط بطلاب                            | يُرفض بـ `LEVEL_IN_USE`                                                            |
| ⬜  | الكورسات   | نشر كورس بدون دروس                               | يُرفض مع رسالة واضحة                                                               |
| 🟩  | Explore    | طالب مستوى 2                                     | يرى كورسات المستوى 2 المنشورة فقط                                                  |
| ⬜  | Explore    | طالب يفتح كورس مستوى آخر برابط مباشر             | 403 `LEVEL_MISMATCH`                                                               |
| ⬜  | التسجيل    | طالب يدخل كود كورس مستواه                        | يظهر في كورساتي، وللمدرس إشعار لحظي + إيميل                                        |
| 🟩  | التسجيل    | إدخال الكود مرتين لنفس الكورس                    | لا يتكرر التسجيل ولا الإشعار (`alreadyEnrolled`)                                   |
| 🟩  | التقدّم    | إكمال 5 من 10 دروس                               | `progressPercent = 50`                                                             |
| 🟩  | الفيديو    | إغلاق الدرس وإعادة فتحه                          | يستكمل من آخر موضع محفوظ                                                           |
| ⬜  | الكويز     | جلب أسئلة الكويز                                 | لا يوجد `isCorrect` في الرد                                                        |
| ⬜  | الكويز     | تسليم بعد انتهاء الوقت                           | يُحتسب تلقائيًا بما أُجيب قبل الانتهاء                                             |
| ⬜  | الكويز     | محاولة زائدة على `MaxAttempts`                   | خطأ `ATTEMPTS_EXCEEDED`                                                            |
| ⬜  | الكويز     | سؤال متعدد الإجابات باختيار ناقص                 | درجة صفر لذلك السؤال                                                               |
| ⬜  | الشهادة    | إنهاء كل الدروس والنجاح في الكويزات              | تظهر شهادة `Available` مع إشعار                                                    |
| ⬜  | الشهادة    | الطالب يضغط استلام                               | تصبح `Claimed`، وللمدرس إشعار وتظهر في صفحة الشهادات                               |
| 🟩  | الشهادة    | التحقق برقمها من صفحة عامة                       | تظهر بيانات الطالب والكورس                                                         |
| ⬜  | المذكرات   | طلب مذكرة لكورس غير مسجَّل فيه                   | يُرفض `NOT_ENROLLED`                                                               |
| ⬜  | المذكرات   | طلب ثانٍ لنفس الكورس وهناك طلب معلّق             | يُرفض `NOTE_ALREADY_PENDING`                                                       |
| ⬜  | المذكرات   | المدرس يسلّم بملف PDF                            | للطالب إشعار لحظي + إيميل بالمرفق، ويحمّل الملف من الموقع                          |
| ⬜  | المذكرات   | طالب آخر يطلب رابط الملف                         | 403                                                                                |
| ⬜  | الشات      | الطالب يرسل رسالة والمدرس متصل                   | تصل فورًا مع إشعار، ويُرسل إيميل بحسب الـ Throttling                               |
| 🟩  | الشات      | المدرس يفتح المحادثة                             | تُعلَّم مقروءة، ويظهر للطالب "مقروء" ويُصفَّر العدّاد                              |
| ⬜  | الشات      | انقطاع الإنترنت ثم عودته                         | يعيد الاتصال تلقائيًا ويجلب الرسائل الفائتة                                        |
| ⬜  | الإشعارات  | تعليم الكل كمقروء                                | العدّاد يصبح صفرًا في كل التبويبات المفتوحة                                        |
| ⬜  | الإيميل    | فشل SMTP مؤقت                                    | يُعاد إرساله حتى 5 محاولات ولا يتعطل الطلب الأصلي                                  |
| ⬜  | الإيميل    | إعادة تشغيل التطبيق وفي الطابور رسائل            | تُرسل بعد الإقلاع                                                                  |
| ⬜  | اللغة      | التبديل بين العربية والإنجليزية                  | تتغير النصوص واتجاه الصفحة (RTL/LTR) دون Refresh                                   |
| ⬜  | الموبايل   | فتح الصفحات على شاشة 375px                       | واجهة متجاوبة بدون Scroll أفقي                                                     |
| ⬜  | الأداء     | قائمة 1000 طالب                                  | ترقيم صفحات والاستجابة أقل من ثانية                                                |
| 🟩  | كود الكورس | إنشاء كورس جديد                                  | يُولَّد كود فريد من 8 أحرف تلقائيًا ويظهر للمدرس مع زر نسخ                         |
| ⬜  | كود الكورس | طالب يدخل الكود الصحيح لكورس مستواه              | ينضم ويُفتح له الكورس دائمًا، ويصل المدرس إشعار + إيميل                            |
| ⬜  | كود الكورس | نفس الطالب يعود للكورس لاحقًا                    | يفتح مباشرة بدون طلب كود                                                           |
| 🟩  | كود الكورس | كود خاطئ 5 مرات متتالية                          | قفل 10 دقائق `ACCESS_CODE_LOCKED`                                                  |
| ⬜  | كود الكورس | كود كورس من مستوى آخر                            | يُرفض `LEVEL_MISMATCH`                                                             |
| ⬜  | كود الكورس | المدرس يجدّد الكود                               | القديم لا يعمل للمنضمين الجدد، والمسجَّلون يستمرون بلا تأثر                        |
| ⬜  | كود الكورس | فحص كل ردود الـ API للطالب                       | لا يظهر حقل `accessCode` في أي منها                                                |
| 🟩  | التقييم    | طالب لم يُنهِ الكورس يحاول التقييم               | يُرفض `REVIEW_NOT_ALLOWED`                                                         |
| ⬜  | التقييم    | إنهاء الكورس                                     | يصل الطالب إشعار + إيميل بطلب التقييم ويظهر النموذج                                |
| ⬜  | التقييم    | إرسال تقييم                                      | يُحفظ، ويصل المدرس إشعار لحظي + إيميل، ويظهر في صفحة التقييمات كجديد               |
| 🟩  | التقييم    | تقييم مجهول                                      | المدرس يرى التقييم بدون اسم الطالب في كل الردود                                    |
| 🟩  | التقييم    | تقييم ثانٍ لنفس الكورس                           | يُرفض `REVIEW_ALREADY_EXISTS` والتعديل عبر PUT                                     |
| 🟩  | التقييم    | اشتراط التقييم قبل الشهادة مفعّل                 | استلام الشهادة بدون تقييم يُرفض `REVIEW_REQUIRED`                                  |
| 🟩  | التقييم    | ملخص التقييمات                                   | المتوسط والتوزيع ونسبة التوصية صحيحة ويتغيران بفلتر الكورس                         |

### الاختبارات الآلية المقترحة

- ⬜ **Unit Tests** (xUnit): حساب التقدّم، شروط الإنهاء، تصحيح الكويز بأنواع الأسئلة، قواعد الـ Throttling.
- 🟩 **Integration Tests** (`WebApplicationFactory` + SQL Server محلي): الصلاحيات ومطابقة المستوى والملكية على كل Endpoint. _(تم 96 اختبار تكامل؛ غير مغطّى آليًا: الكويزات، الشات/Hub، إرسال الإيميل، تحميل PDF الشهادة)_
- ⬜ **Angular**: اختبارات للـ Guards والـ Interceptors والـ Stores الأساسية.

## 17) النشر والاستضافة (MonsterASP.NET — Premium Single)

### 17.1 الاستضافة المختارة

ردّ دعم **MonsterASP.NET** أكد دعم كل متطلبات المشروع على باقات **Premium**، ورشّحوا **Premium Single** (موقع واحد + داتابيز واحدة) كنقطة بداية، وهي مناسبة لأن الـ Angular يُقدَّم من نفس تطبيق الـ API.

|     | المتطلب              | ما أكده الدعم                                                                         |
| --- | -------------------- | ------------------------------------------------------------------------------------- |
| ⬜  | .NET 8               | مدعوم (ASP.NET Core 8)                                                                |
| ⬜  | WebSockets / SignalR | مدعوم، ويستخدم SignalR الـ WebSockets                                                 |
| ⬜  | SQL Server           | إصدار 2025، سعة 2 GB لكل داتابيز (إضافة 2 GB مقابل 1$ شهريًا)                         |
| ⬜  | Angular داخل wwwroot | مدعوم مع `MapFallbackToFile("index.html")`                                            |
| ⬜  | SMTP الصادر          | مسموح بما فيه Gmail على 587، والإرسال الجماعي (Bulk) غير مسموح                        |
| ⬜  | الخدمات الخلفية      | `BackgroundService` مدعوم مع `AlwaysRunning` وPreload؛ قد يحدث Recycling دوري للصيانة |
| ⬜  | التخزين              | 25 GB للموقع (إضافة 25 GB مقابل 1$ شهريًا)                                            |
| ⬜  | SSL والدومين         | SSL مجاني ودومين خاص مدعومان                                                          |
| ⬜  | الذاكرة              | 512 MB RAM للموقع                                                                     |
| ⬜  | الاسترجاع            | ضمان استرجاع كامل خلال 14 يومًا                                                       |

الأسعار والمواصفات تُراجَع من صفحة الأسعار الرسمية قبل الاشتراك: `https://www.monsterasp.net/Pricing/`.

### 17.2 خطوات النشر

1. ⬜ ضبط `appsettings.Production.json` (الاتصال بالداتابيز، JWT، SMTP، `PublicBaseUrl`).
2. ⬜ بناء الواجهة: `ng build --configuration production`.
3. ⬜ نسخ ناتج البناء (`dist/<app>/browser`) إلى `src/LmsPlatform.API/wwwroot` (مع إبقاء مجلد `uploads`).
4. ⬜ نشر الـ API: `dotnet publish src/LmsPlatform.API -c Release -o ./publish`.
5. ⬜ إنشاء الداتابيز من لوحة التحكم، وتجهيز سكريبت الـ Migrations: `dotnet ef migrations script --idempotent -o schema.sql` وتشغيله على داتابيز الاستضافة.
6. ⬜ رفع محتوى `publish` للاستضافة (Web Deploy أو FTP من لوحة التحكم).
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

```text
// Program.cs
builder.Services.Configure<FormOptions>(o => o.MultipartBodyLengthLimit = 30 * 1024 * 1024);
builder.WebHost.ConfigureKestrel(o => o.Limits.MaxRequestBodySize = 30 * 1024 * 1024);

<!-- web.config (IIS) -->
<security><requestFiltering>
  <requestLimits maxAllowedContentLength="31457280" />
</requestFiltering></security>
```

### 17.4 قائمة الفحص بعد النشر (Smoke Tests)

|     | الفحص               | كيف                                      | المتوقع                                      |
| --- | ------------------- | ---------------------------------------- | -------------------------------------------- |
| ⬜  | الصفحة الرئيسية     | فتح الدومين                              | تظهر صفحة الدخول بدون أخطاء Console          |
| ⬜  | Deep Link           | فتح `/student/explore` مباشرة ثم Refresh | لا يظهر 404                                  |
| ⬜  | الدخول              | تسجيل دخول المدرس ثم طالب                | تحويل صحيح حسب الدور                         |
| 🟩  | WebSockets          | DevTools ← Network ← WS                  | اتصال `/hubs/app` بحالة 101 وليس LongPolling |
| ⬜  | الشات اللحظي        | نافذتان (مدرس وطالب)                     | الرسالة تصل فورًا بدون Refresh               |
| ⬜  | الإشعار اللحظي      | تسجيل طالب في كورس                       | يصل المدرس إشعار فوري وإيميل                 |
| 🟩  | SMTP                | إشعار إيميل حقيقي                        | يصل للـ Gmail خلال دقيقة                     |
| ⬜  | الـ Worker بعد خمول | ترك الموقع 30 دقيقة ثم إرسال إشعار       | يصل الإيميل                                  |
| ⬜  | رفع الملفات         | رفع PDF بحجم قريب من 20 MB               | ينجح، والتحميل يتطلب صلاحية                  |
| ⬜  | الشهادة             | استلام وتحميل PDF                        | عربي سليم وQR يعمل                           |
| 🟩  | الصحة               | `GET /health`                            | `200 Healthy` (يشمل الاتصال بالداتابيز)      |

### 17.5 المراقبة والنسخ الاحتياطي

- 🟩 Serilog إلى ملفات يومية في `App_Data/logs` مع حذف الأقدم من 30 يومًا.
- 🟩 Endpoint `GET /health` لفحص التطبيق والداتابيز.
- ⬜ نسخ احتياطي دوري للداتابيز من لوحة الاستضافة، ونسخة أسبوعية لمجلد `App_Data` و`uploads` (يدويًا أو بسكريبت).
- ⬜ مراقبة مساحة الداتابيز (2 GB) ومساحة الملفات (25 GB) شهريًا.

## ملحق أ) أمثلة Request / Response

### تسجيل الدخول

```text
POST /api/auth/login
{ "userName": "ahmed.ali", "password": "Temp#1234" }

200 OK
{
  "accessToken": "eyJhbGciOi...",
  "refreshToken": "q8Zt1v...",
  "expiresAt": "2026-10-24T12:30:00Z",
  "user": { "id": 12, "fullName": "أحمد علي", "role": "Student",
            "levelId": 2, "levelName": "المستوى الثاني",
            "mustChangePassword": true, "avatarUrl": null }
}
```

### إنشاء طالب (المدرس)

```text
POST /api/students
{ "fullName": "أحمد علي", "userName": "ahmed.ali", "email": "ahmed@example.com",
  "phone": "01012345678", "password": "Temp#1234", "levelId": 2, "sendWelcomeEmail": true }

201 Created   Location: /api/students/12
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
{ "courseId": 5, "title": "أساسيات الفيزياء", "progressPercent": 35.5, "lastLessonId": 31,
  "sections": [ {
      "id": 1, "title": "الحركة",
      "lessons": [ { "id": 31, "title": "مقدمة", "lessonType": "Video",
                     "contentUrl": "https://youtu.be/xxxx", "durationSeconds": 620,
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
  files[] = note-physics.pdf        (حتى 5 ملفات)
  reply   = "تفضل المذكرة، بالتوفيق"

200 OK
{ "id": 17, "status": "Delivered", "processedAt": "2026-10-24T13:00:00Z",
  "files": [ { "id": 3, "fileName": "note-physics.pdf", "sizeBytes": 1048576 } ] }
```

### الشات والإشعارات (SignalR)

```text
// العميل
await connection.invoke("SendMessage", 15, "السلام عليكم يا أستاذ");
connection.on("ReceiveMessage", m => chatStore.add(m));
connection.on("ReceiveNotification", n => notificationStore.add(n));

// الرسالة المستلَمة
{ "id": 901, "conversationId": 15, "senderId": 12, "content": "السلام عليكم يا أستاذ",
  "attachmentUrl": null, "sentAt": "2026-10-24T11:05:00Z" }

// الإشعار المستلَم
{ "id": 5521, "type": "StudentEnrolled", "title": "تسجيل جديد",
  "body": "أحمد علي سجّل في كورس أساسيات الفيزياء",
  "actionUrl": "/teacher/courses/5?tab=students", "isRead": false,
  "createdAt": "2026-10-24T11:00:00Z" }
```

### لوحة تحكم المدرس

```text
GET /api/teacher/dashboard
{ "totals": { "students": 120, "courses": 8, "publishedCourses": 6, "enrollments": 340,
              "certificatesClaimed": 45, "pendingNotes": 4, "unreadMessages": 7 },
  "enrollmentsLast30Days": [ { "date": "2026-10-01", "count": 5 } ],
  "studentsPerLevel": [ { "levelName": "المستوى الأول", "count": 50 } ],
  "topCourses": [ { "courseId": 5, "title": "...", "enrollments": 80 } ],
  "latestEnrollments": [ { "studentName": "...", "courseTitle": "...", "at": "..." } ],
  "latestCertificates": [ { "studentName": "...", "courseTitle": "...", "claimedAt": "..." } ] }
```

### الانضمام لكورس بالكود

```text
POST /api/student/courses/5/enroll
{ "accessCode": "K7M2-9QXP" }

200 OK
{ "enrollmentId": 301, "courseId": 5, "alreadyEnrolled": false }

// أو بالكود فقط من حقل "انضم بكود"
POST /api/student/courses/join
{ "accessCode": "k7m2 9qxp" }      // يُنظَّف تلقائيًا إلى K7M29QXP

// كود خاطئ
400 Bad Request
{ "title": "Invalid access code", "status": 400, "code": "INVALID_ACCESS_CODE", "attemptsLeft": 3 }

// قفل مؤقت
429 Too Many Requests
{ "status": 429, "code": "ACCESS_CODE_LOCKED", "retryAfterSeconds": 540 }
```

### تجديد كود الكورس (المدرس)

```text
POST /api/courses/5/access-code/regenerate
200 OK
{ "accessCode": "M4TQ-82HZ", "accessCodeUpdatedAt": "2026-10-25T09:00:00Z" }
```

### تقييم الكورس (الطالب)

```text
POST /api/student/courses/5/review
{ "rating": 4, "contentRating": 5, "explanationRating": 4,
  "likedText": "الشرح مبسط وواضح", "improveText": "محتاج أمثلة أكتر في الدرس الأخير",
  "wouldRecommend": true, "isAnonymous": false }

201 Created
{ "id": 61, "courseId": 5, "rating": 4, "createdAt": "2026-10-25T10:00:00Z" }
```

### ملخص التقييمات (المدرس)

```text
GET /api/teacher/reviews/summary?courseId=5
200 OK
{ "count": 42, "averageRating": 4.3, "avgContent": 4.5, "avgExplanation": 4.2,
  "recommendPercent": 91,
  "distribution": { "1": 0, "2": 2, "3": 5, "4": 15, "5": 20 },
  "monthlyTrend": [ { "month": "2026-09", "count": 12, "average": 4.1 } ] }

GET /api/teacher/reviews?courseId=5&unseenOnly=true
{ "items": [ { "id": 61, "courseTitle": "أساسيات الفيزياء", "rating": 4,
               "likedText": "...", "improveText": "...", "wouldRecommend": true,
               "createdAt": "...", "isSeen": false,
               "student": { "id": 12, "fullName": "أحمد علي" } } ],   // student = null لو مجهول
  "total": 1, "page": 1, "pageSize": 20 }
```

### خطأ تحقق

```text
400 Bad Request
{ "title": "Validation failed", "status": 400, "code": "VALIDATION_ERROR",
  "errors": { "userName": [ "اسم المستخدم مستخدم بالفعل" ] },
  "traceId": "00-9f2c..." }
```

## ملحق ب) سكريبت قاعدة البيانات (T-SQL)

- ⬜ المرجع التنفيذي هو **EF Core Migrations**؛ هذا السكريبت للمراجعة أو للطوارئ.
- ⬜ توليد سكريبت الـ Migrations للاستضافة: `dotnet ef migrations script --idempotent -o schema.sql`

```sql
-- LmsPlatform | SQL Server 2019+ | مرجع للـ Schema (الأساس هو EF Core Migrations)

CREATE TABLE dbo.Levels (
  Id int IDENTITY(1,1) PRIMARY KEY,
  Name nvarchar(100) NOT NULL,
  SortOrder int NOT NULL,
  IsActive bit NOT NULL DEFAULT 1,
  CONSTRAINT UQ_Levels_Name UNIQUE (Name)
);

CREATE TABLE dbo.Users (
  Id int IDENTITY(1,1) PRIMARY KEY,
  FullName nvarchar(150) NOT NULL,
  UserName nvarchar(50) NOT NULL,
  Email nvarchar(256) NOT NULL,
  PasswordHash nvarchar(500) NOT NULL,
  Role tinyint NOT NULL CHECK (Role IN (1,2)),            -- 1 Teacher, 2 Student
  LevelId int NULL REFERENCES dbo.Levels(Id),
  Phone nvarchar(20) NULL,
  AvatarUrl nvarchar(500) NULL,
  IsActive bit NOT NULL DEFAULT 1,
  MustChangePassword bit NOT NULL DEFAULT 1,
  CreatedByUserId int NULL REFERENCES dbo.Users(Id),
  CreatedAt datetime2 NOT NULL DEFAULT SYSUTCDATETIME(),
  LastLoginAt datetime2 NULL,
  IsDeleted bit NOT NULL DEFAULT 0,
  CONSTRAINT UQ_Users_UserName UNIQUE (UserName),
  CONSTRAINT CK_Users_StudentLevel CHECK (Role = 1 OR LevelId IS NOT NULL)
);
CREATE INDEX IX_Users_Email ON dbo.Users(Email);
CREATE INDEX IX_Users_Role_Level ON dbo.Users(Role, LevelId) WHERE IsDeleted = 0;

CREATE TABLE dbo.RefreshTokens (
  Id int IDENTITY(1,1) PRIMARY KEY,
  UserId int NOT NULL REFERENCES dbo.Users(Id) ON DELETE CASCADE,
  TokenHash nvarchar(200) NOT NULL,
  CreatedAt datetime2 NOT NULL DEFAULT SYSUTCDATETIME(),
  ExpiresAt datetime2 NOT NULL,
  CreatedByIp nvarchar(45) NULL,
  RevokedAt datetime2 NULL,
  ReplacedByTokenHash nvarchar(200) NULL
);
CREATE INDEX IX_RefreshTokens_TokenHash ON dbo.RefreshTokens(TokenHash);
CREATE INDEX IX_RefreshTokens_UserId ON dbo.RefreshTokens(UserId);

CREATE TABLE dbo.Courses (
  Id int IDENTITY(1,1) PRIMARY KEY,
  TeacherId int NOT NULL REFERENCES dbo.Users(Id),
  LevelId int NOT NULL REFERENCES dbo.Levels(Id),
  Title nvarchar(200) NOT NULL,
  ShortDescription nvarchar(500) NULL,
  Description nvarchar(max) NULL,
  ThumbnailUrl nvarchar(500) NULL,
  IsPublished bit NOT NULL DEFAULT 0,
  CertificateEnabled bit NOT NULL DEFAULT 1,
  AccessCode nvarchar(12) NOT NULL,                              -- كود الدخول (8 أحرف بدون شرطة)
  AccessCodeUpdatedAt datetime2 NOT NULL DEFAULT SYSUTCDATETIME(),
  ReviewRequiredForCertificate bit NOT NULL DEFAULT 0,
  SortOrder int NOT NULL DEFAULT 0,
  CreatedAt datetime2 NOT NULL DEFAULT SYSUTCDATETIME(),
  UpdatedAt datetime2 NULL,
  IsDeleted bit NOT NULL DEFAULT 0,
  CONSTRAINT CK_Courses_AccessCode CHECK (LEN(AccessCode) = 8)
);
CREATE INDEX IX_Courses_Level_Published ON dbo.Courses(LevelId, IsPublished) WHERE IsDeleted = 0;
CREATE UNIQUE INDEX UX_Courses_AccessCode ON dbo.Courses(AccessCode);

CREATE TABLE dbo.Sections (
  Id int IDENTITY(1,1) PRIMARY KEY,
  CourseId int NOT NULL REFERENCES dbo.Courses(Id) ON DELETE CASCADE,
  Title nvarchar(200) NOT NULL,
  SortOrder int NOT NULL
);
CREATE INDEX IX_Sections_Course ON dbo.Sections(CourseId, SortOrder);

CREATE TABLE dbo.Lessons (
  Id int IDENTITY(1,1) PRIMARY KEY,
  SectionId int NOT NULL REFERENCES dbo.Sections(Id) ON DELETE CASCADE,
  Title nvarchar(200) NOT NULL,
  LessonType tinyint NOT NULL CHECK (LessonType IN (1,2,3)),   -- 1 Video, 2 Pdf, 3 Text
  ContentUrl nvarchar(500) NULL,
  TextContent nvarchar(max) NULL,
  DurationSeconds int NULL,
  SortOrder int NOT NULL
);
CREATE INDEX IX_Lessons_Section ON dbo.Lessons(SectionId, SortOrder);

CREATE TABLE dbo.Quizzes (
  Id int IDENTITY(1,1) PRIMARY KEY,
  CourseId int NOT NULL REFERENCES dbo.Courses(Id) ON DELETE CASCADE,
  SectionId int NULL REFERENCES dbo.Sections(Id),              -- NO ACTION (يُصفَّر من التطبيق قبل حذف القسم)
  Title nvarchar(200) NOT NULL,
  Description nvarchar(1000) NULL,
  PassingPercent tinyint NOT NULL DEFAULT 60 CHECK (PassingPercent BETWEEN 1 AND 100),
  TimeLimitMinutes int NULL CHECK (TimeLimitMinutes IS NULL OR TimeLimitMinutes > 0),
  MaxAttempts int NULL CHECK (MaxAttempts IS NULL OR MaxAttempts > 0),
  ShuffleQuestions bit NOT NULL DEFAULT 0,
  ShowCorrectAnswers bit NOT NULL DEFAULT 1,
  IsRequiredForCertificate bit NOT NULL DEFAULT 1,
  IsPublished bit NOT NULL DEFAULT 0,
  SortOrder int NOT NULL DEFAULT 0,
  CreatedAt datetime2 NOT NULL DEFAULT SYSUTCDATETIME()
);
CREATE INDEX IX_Quizzes_Course ON dbo.Quizzes(CourseId);

CREATE TABLE dbo.Questions (
  Id int IDENTITY(1,1) PRIMARY KEY,
  QuizId int NOT NULL REFERENCES dbo.Quizzes(Id) ON DELETE CASCADE,
  Text nvarchar(2000) NOT NULL,
  QuestionType tinyint NOT NULL CHECK (QuestionType IN (1,2,3)), -- 1 Single, 2 Multiple, 3 TrueFalse
  Points decimal(5,2) NOT NULL DEFAULT 1 CHECK (Points > 0),
  ImageUrl nvarchar(500) NULL,
  Explanation nvarchar(1000) NULL,
  SortOrder int NOT NULL
);
CREATE INDEX IX_Questions_Quiz ON dbo.Questions(QuizId, SortOrder);

CREATE TABLE dbo.QuestionOptions (
  Id int IDENTITY(1,1) PRIMARY KEY,
  QuestionId int NOT NULL REFERENCES dbo.Questions(Id) ON DELETE CASCADE,
  Text nvarchar(1000) NOT NULL,
  IsCorrect bit NOT NULL,
  SortOrder int NOT NULL
);
CREATE INDEX IX_QuestionOptions_Question ON dbo.QuestionOptions(QuestionId);

CREATE TABLE dbo.QuizAttempts (
  Id int IDENTITY(1,1) PRIMARY KEY,
  QuizId int NOT NULL REFERENCES dbo.Quizzes(Id),
  StudentId int NOT NULL REFERENCES dbo.Users(Id),
  AttemptNumber int NOT NULL,
  StartedAt datetime2 NOT NULL DEFAULT SYSUTCDATETIME(),
  SubmittedAt datetime2 NULL,
  Score decimal(7,2) NULL,
  TotalPoints decimal(7,2) NOT NULL,
  Percent decimal(5,2) NULL,
  IsPassed bit NULL
);
CREATE INDEX IX_QuizAttempts_Quiz_Student ON dbo.QuizAttempts(QuizId, StudentId);

CREATE TABLE dbo.AttemptAnswers (
  Id int IDENTITY(1,1) PRIMARY KEY,
  AttemptId int NOT NULL REFERENCES dbo.QuizAttempts(Id) ON DELETE CASCADE,
  QuestionId int NOT NULL REFERENCES dbo.Questions(Id),
  OptionId int NOT NULL REFERENCES dbo.QuestionOptions(Id),
  CONSTRAINT UQ_AttemptAnswers UNIQUE (AttemptId, QuestionId, OptionId)
);

CREATE TABLE dbo.Enrollments (
  Id int IDENTITY(1,1) PRIMARY KEY,
  StudentId int NOT NULL REFERENCES dbo.Users(Id),
  CourseId int NOT NULL REFERENCES dbo.Courses(Id),
  EnrolledAt datetime2 NOT NULL DEFAULT SYSUTCDATETIME(),
  ProgressPercent decimal(5,2) NOT NULL DEFAULT 0 CHECK (ProgressPercent BETWEEN 0 AND 100),
  LastAccessedAt datetime2 NULL,
  CompletedAt datetime2 NULL,
  CONSTRAINT UQ_Enrollments UNIQUE (StudentId, CourseId)
);
CREATE INDEX IX_Enrollments_Course ON dbo.Enrollments(CourseId);

CREATE TABLE dbo.LessonProgress (
  Id int IDENTITY(1,1) PRIMARY KEY,
  EnrollmentId int NOT NULL REFERENCES dbo.Enrollments(Id) ON DELETE CASCADE,
  LessonId int NOT NULL REFERENCES dbo.Lessons(Id) ON DELETE CASCADE,
  IsCompleted bit NOT NULL DEFAULT 0,
  CompletedAt datetime2 NULL,
  LastPositionSeconds int NOT NULL DEFAULT 0,
  CONSTRAINT UQ_LessonProgress UNIQUE (EnrollmentId, LessonId)
);

CREATE TABLE dbo.Certificates (
  Id int IDENTITY(1,1) PRIMARY KEY,
  EnrollmentId int NOT NULL REFERENCES dbo.Enrollments(Id),
  StudentId int NOT NULL REFERENCES dbo.Users(Id),
  CourseId int NOT NULL REFERENCES dbo.Courses(Id),
  CertificateNumber nvarchar(30) NOT NULL,
  Status tinyint NOT NULL DEFAULT 1 CHECK (Status IN (1,2)),   -- 1 Available, 2 Claimed
  IssuedAt datetime2 NOT NULL DEFAULT SYSUTCDATETIME(),
  ClaimedAt datetime2 NULL,
  CONSTRAINT UQ_Certificates_Enrollment UNIQUE (EnrollmentId),
  CONSTRAINT UQ_Certificates_Number UNIQUE (CertificateNumber)
);
CREATE INDEX IX_Certificates_Course_Status ON dbo.Certificates(CourseId, Status);

CREATE TABLE dbo.CourseReviews (
  Id int IDENTITY(1,1) PRIMARY KEY,
  EnrollmentId int NOT NULL REFERENCES dbo.Enrollments(Id),
  CourseId int NOT NULL REFERENCES dbo.Courses(Id),
  StudentId int NOT NULL REFERENCES dbo.Users(Id),
  Rating tinyint NOT NULL CHECK (Rating BETWEEN 1 AND 5),
  ContentRating tinyint NULL CHECK (ContentRating BETWEEN 1 AND 5),
  ExplanationRating tinyint NULL CHECK (ExplanationRating BETWEEN 1 AND 5),
  LikedText nvarchar(2000) NULL,
  ImproveText nvarchar(2000) NULL,
  WouldRecommend bit NULL,
  IsAnonymous bit NOT NULL DEFAULT 0,
  CreatedAt datetime2 NOT NULL DEFAULT SYSUTCDATETIME(),
  UpdatedAt datetime2 NULL,
  TeacherSeenAt datetime2 NULL,
  CONSTRAINT UQ_CourseReviews_Enrollment UNIQUE (EnrollmentId)
);
CREATE INDEX IX_CourseReviews_Course ON dbo.CourseReviews(CourseId, CreatedAt DESC);

CREATE TABLE dbo.NoteRequests (
  Id int IDENTITY(1,1) PRIMARY KEY,
  StudentId int NOT NULL REFERENCES dbo.Users(Id),
  CourseId int NOT NULL REFERENCES dbo.Courses(Id),
  Message nvarchar(1000) NULL,
  Status tinyint NOT NULL DEFAULT 1 CHECK (Status IN (1,2,3)),  -- 1 Pending, 2 Delivered, 3 Rejected
  RequestedAt datetime2 NOT NULL DEFAULT SYSUTCDATETIME(),
  ProcessedAt datetime2 NULL,
  TeacherReply nvarchar(1000) NULL,
  ProcessedByUserId int NULL REFERENCES dbo.Users(Id)
);
CREATE INDEX IX_NoteRequests_Status ON dbo.NoteRequests(Status, RequestedAt DESC);
CREATE UNIQUE INDEX UX_NoteRequests_OnePending
  ON dbo.NoteRequests(StudentId, CourseId) WHERE Status = 1;

CREATE TABLE dbo.NoteRequestFiles (
  Id int IDENTITY(1,1) PRIMARY KEY,
  NoteRequestId int NOT NULL REFERENCES dbo.NoteRequests(Id) ON DELETE CASCADE,
  FileName nvarchar(260) NOT NULL,
  FilePath nvarchar(500) NOT NULL,
  ContentType nvarchar(100) NOT NULL,
  SizeBytes bigint NOT NULL,
  UploadedAt datetime2 NOT NULL DEFAULT SYSUTCDATETIME()
);

CREATE TABLE dbo.Conversations (
  Id int IDENTITY(1,1) PRIMARY KEY,
  TeacherId int NOT NULL REFERENCES dbo.Users(Id),
  StudentId int NOT NULL REFERENCES dbo.Users(Id),
  CreatedAt datetime2 NOT NULL DEFAULT SYSUTCDATETIME(),
  LastMessageAt datetime2 NULL,
  LastMessagePreview nvarchar(200) NULL,
  TeacherUnreadCount int NOT NULL DEFAULT 0,
  StudentUnreadCount int NOT NULL DEFAULT 0,
  CONSTRAINT UQ_Conversations UNIQUE (TeacherId, StudentId)
);

CREATE TABLE dbo.ChatMessages (
  Id bigint IDENTITY(1,1) PRIMARY KEY,
  ConversationId int NOT NULL REFERENCES dbo.Conversations(Id) ON DELETE CASCADE,
  SenderId int NOT NULL REFERENCES dbo.Users(Id),
  Content nvarchar(4000) NOT NULL,
  AttachmentUrl nvarchar(500) NULL,
  AttachmentName nvarchar(260) NULL,
  IsRead bit NOT NULL DEFAULT 0,
  ReadAt datetime2 NULL,
  SentAt datetime2 NOT NULL DEFAULT SYSUTCDATETIME()
);
CREATE INDEX IX_ChatMessages_Conv_SentAt ON dbo.ChatMessages(ConversationId, SentAt DESC);

CREATE TABLE dbo.Notifications (
  Id bigint IDENTITY(1,1) PRIMARY KEY,
  UserId int NOT NULL REFERENCES dbo.Users(Id) ON DELETE CASCADE,
  Type tinyint NOT NULL,
  Title nvarchar(200) NOT NULL,
  Body nvarchar(500) NOT NULL,
  RelatedEntityType nvarchar(50) NULL,
  RelatedEntityId int NULL,
  ActionUrl nvarchar(300) NULL,
  IsRead bit NOT NULL DEFAULT 0,
  ReadAt datetime2 NULL,
  CreatedAt datetime2 NOT NULL DEFAULT SYSUTCDATETIME()
);
CREATE INDEX IX_Notifications_User ON dbo.Notifications(UserId, IsRead, CreatedAt DESC);

CREATE TABLE dbo.EmailOutbox (
  Id bigint IDENTITY(1,1) PRIMARY KEY,
  ToEmail nvarchar(256) NOT NULL,
  Subject nvarchar(300) NOT NULL,
  BodyHtml nvarchar(max) NOT NULL,
  AttachmentPaths nvarchar(max) NULL,
  Status tinyint NOT NULL DEFAULT 0 CHECK (Status IN (0,1,2)),  -- 0 Pending, 1 Sent, 2 Failed
  Attempts int NOT NULL DEFAULT 0,
  LastError nvarchar(1000) NULL,
  CreatedAt datetime2 NOT NULL DEFAULT SYSUTCDATETIME(),
  NextAttemptAt datetime2 NULL,
  SentAt datetime2 NULL
);
CREATE INDEX IX_EmailOutbox_Status ON dbo.EmailOutbox(Status, NextAttemptAt);

-- بيانات أولية للمستويات (حساب المدرس يُنشأ من التطبيق لأن كلمة المرور تُهشَّر هناك)
INSERT INTO dbo.Levels (Name, SortOrder) VALUES (N'المستوى الأول', 1), (N'المستوى الثاني', 2), (N'المستوى الثالث', 3);
```

---

_نهاية المرجع._
