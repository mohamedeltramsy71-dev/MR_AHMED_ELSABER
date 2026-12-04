# تقدّم مشروع LmsPlatform (الباك إند)

> آخر تحديث: 2026-12-04
> الريبو: https://github.com/mohamedeltramsy71-dev/MR_AHMED_ELSABER (Private)
> المسار المحلي: `D:\projects-frelance\Ahmed_ELsaber\LmsPlatform`
> المرجع: `backend-reference.md` + وثيقة المتطلبات v1.2

🟩 = تم ، ⬜ = لم يتم بعد

---

## 1) البيئة والإعداد

- 🟩 .NET SDK مثبّت على 8.0.x عبر `global.json` (لأن عندك SDK 11 تجريبي هو الافتراضي).
- 🟩 SQL Server: `DESKTOP-09JL97C\SQLEXPRESS` (Windows Authentication).
- 🟩 `dotnet-ef` نسخة 10.0.8 (تعمل مع EF Core 8).
- 🟩 الـ Solution والـ 6 مشاريع والمراجع بينها (Domain ← Application ← Infrastructure/API).
- 🟩 `.gitignore` + أول commit + الرفع على GitHub.

## 2) حزم NuGet المثبّتة

| المشروع | الحزم |
|---|---|
| Application | FluentValidation 11.x + DI Extensions، Mapster، EF Core 8.0.x، Options / DI.Abstractions / Caching.Abstractions 8.0.x، Microsoft.AspNetCore.Identity 2.2 (PasswordHasher) |
| Infrastructure | EF Core SqlServer + Design 8.0.x، IdentityModel.Tokens 7.x، System.IdentityModel.Tokens.Jwt 7.x، MailKit، QuestPDF، QRCoder، Hosting.Abstractions، Options.ConfigurationExtensions، Configuration.Binder |
| API | JwtBearer 8.0.x، EF Core Design، Serilog.AspNetCore، Serilog.Sinks.File، Swashbuckle 6.x |

## 3) المرحلة 1: الأساس (مكتملة 🟩)

- 🟩 Domain: `BaseEntity`، `ISoftDeletable`، 7 Enums، 21 Entity
- 🟩 Application: `IAppDbContext`، `IDateTimeProvider`، 6 Options
- 🟩 Infrastructure: `AppDbContext` (Soft Delete filters + UTC converter)، 21 Configuration، `DbSeeder`، `DependencyInjection`
- 🟩 Migration `Initial` اتطبّقت (21 جدول) + Seed (3 مستويات + حساب المدرس)

## 4) المرحلة 2: المصادقة (مكتملة 🟩 ما عدا Rate Limiting)

- 🟩 Common: `ErrorCodes`، `PagedResult<T>`، 5 Exceptions
- 🟩 `ExceptionHandlingMiddleware` (ProblemDetails + `code` + `traceId` + `errors`)
- 🟩 `ValidationFilter` (FluentValidation تلقائي على الـ body)
- 🟩 JWT: `ICurrentUser`/`CurrentUser`، `ITokenService`/`JwtTokenService`، `JwtExtensions` (+ `access_token` للـ SignalR)، Policies `TeacherOnly`/`StudentOnly`
- 🟩 Swagger بدعم Bearer
- 🟩 Auth: login (يوزر نيم أو إيميل؛ الإيميل المشترك يُرفض)، refresh بـ Rotation وكشف إعادة الاستخدام، logout، me، change-password
- 🟩 قفل مؤقت (5 محاولات = 10 دقائق `ACCOUNT_LOCKED`) على login وعلى change-password (`IMemoryCache`)
- 🟩 Levels: GET (النشطة للجميع، `includeInactive` للمدرس)، POST، PUT، DELETE (`LEVEL_IN_USE` يشمل المحذوفين soft)
- 🟩 Students: بحث بالصفحات، إنشاء (`USERNAME_TAKEN` يشمل المحذوفين)، تفاصيل (كورسات/اختبارات/شهادات)، تعديل، تغيير المستوى، تفعيل/تعطيل (يسحب الجلسات)، إعادة تعيين كلمة المرور، حذف ناعم
- 🟩 التواريخ بتخرج UTC بحرف `Z`
- ⬜ Rate Limiting على `/auth/login` و `join` (مؤجّل لمرحلة 8)
- ⬜ إيميل الترحيب للطالب `sendWelcomeEmail` (مؤجّل لمرحلة 7)

## 5) المراحل القادمة ⬜

- ⬜ **3. الكورسات** (جارية):
  - 🟩 مولّد كود الدخول (`CourseCode`) + `CourseAccessService` (تجديد الكود) + 17 اختبار وحدة ناجحين
  - 🟩 Courses للمدرس: إنشاء/قائمة/تفاصيل/تعديل/حذف ناعم/نشر وإلغاء نشر/إعدادات/طلاب الكورس
  - 🟩 Sections و Lessons: CRUD + إعادة الترتيب + تنضيف HTML للدرس النصي (HtmlSanitizer)
  - 🟩 رفع الملفات (`IFileStorage`/`LocalFileStorage`): غلاف الكورس، PDF الدرس (فحص الامتداد والـ ContentType والـ Magic Bytes، منع Path Traversal) + قائمة مزوّدين معتمدين لروابط الفيديو (YouTube وVimeo وGoogle Drive) + تحميل الـ PDF للمدرس وللطالب المسجّل فقط
  - 🟩 تجربة الطالب: Explore، تفاصيل الكورس (عناوين فقط بدون كود أو روابط)، الانضمام بالكود (تنظيف الكود، `LEVEL_MISMATCH`، `alreadyEnrolled`، قفل 5 محاولات/10 دقائق بـ `AttemptTracker`)، كورساتي. اتجرّب: Explore والتفاصيل والقفل والانضمام وكورساتي وملف الـ PDF للطالب المسجّل
  - ⬜ لم يُجرَّب بعد: تكرار الانضمام (`alreadyEnrolled`)، `LEVEL_MISMATCH`، إلغاء النشر من جهة الطالب
  - ⬜ إشعار المدرس عند انضمام طالب (مؤجّل لمرحلة 6/7)
  - 🟩 فيديو الدروس بروابط YouTube / Vimeo / Google Drive (بدل Bunny): `VideoUrl` + `videoProvider`/`videoId`/`embedUrl` في `LessonDto` و`LearnLessonDto`. ⬜ لا روابط موقّعة مع يوتيوب (قرار)
- 🟩 4. التعلّم والتقدّم (مكتملة، واتجرّبت: `learn` و`complete` و`position` و`home` وشروط الإنهاء): `ProgressRules`، `ProgressService` (إكمال الدرس، حفظ موضع الفيديو، حساب النسبة، شروط الإنهاء)، `LearningService` (مشغّل الكورس `learn` + `home`)، اختبارات الوحدة
  - ملاحظة: شرط الإنهاء يشمل الكويزات المطلوبة، وإنشاء الشهادة وإشعار التقييم يتوصّلوا في مرحلتي 5 و6
- 🟩 5. الاختبارات والشهادات والتقييمات (مكتملة ما عدا الإشعارات):
  - 🟩 بناء الاختبار للمدرس (أسئلة بقواعد كل نوع، نشر، ترتيب، تقرير المحاولات، قفل التعديل بعد وجود محاولات) + 79 اختبار وحدة
  - 🟩 حل الاختبار للطالب (`QuizGrader` بالمطابقة التامة، مهلة 30 ثانية، محاولة مفتوحة واحدة، مراجعة حسب `showCorrectAnswers`) واتجرّب
  - 🟩 الشهادات: إصدار تلقائي عند الإنهاء، استلام (`REVIEW_REQUIRED`)، قائمة المدرس، تحقق عام للمستلَمة فقط، واتجرّبت
  - 🟩 التقييمات: طالب (إنشاء/تعديل/معلّق) ومدرس (قائمة/ملخص/مقروء)، التقييم المجهول بدون اسم أو معرّف، واتجرّبت
  - 🟩 مولّد PDF الشهادة (QuestPDF + خط Cairo + QR، A4 أفقي RTL) وتحميلها للطالب بعد الاستلام فقط، واتجرّب وشكله ممتاز (بدون Cache، يُولَّد عند كل تحميل)
  - ⬜ إشعارات الشهادة والتقييم (مرحلة 6/7)
- 🟩 6. الوقت الفعلي (مكتملة):
  - 🟩 (اتجرّبت لحظيًا، WebSocket 101) 6.1 الإشعارات + `AppHub` + الحضور (Presence) + مسارات `/api/notifications` + صفحة اختبار للتطوير فقط (`/dev/hub-test.html`)
  - 🟩 (اتجرّب: إرسال، مقروء، كتابة، مرفق) 6.2 الشات (REST + Hub: SendMessage/MarkAsRead/Typing + المرفقات + عدّادات غير المقروء)
  - 🟩 (اتجرّب إشعار الانضمام وعدم تكراره؛ إشعارات الإنهاء والشهادة والتقييم مبنية على نفس الدالة وفيها اختبارات نصوص ولم تُجرَّب يدويًا) 6.3 ربط الإشعارات بالأحداث: انضمام طالب، شهادة متاحة/مستلَمة، طلب تقييم/تقييم جديد، مذكرات
  - ⚠️ قبل النشر: احذف `DevController` ومجلد `DevTools`
- 🟩 7. الإيميلات والمذكرات (مكتملة، والمذكرات بحاجة تجربة يدوية):
  - 🟩 (اتجرّب: وصلت إيميلات حقيقية عبر Gmail، وSMTP غير المُعدّ يُعلَّم Failed بدون إعادة؛ وفيه فحص الأخطاء الإملائية الشائعة في دومين الإيميل عند إنشاء/تعديل الطالب) 7.1 طابور الإيميل (`EmailOutbox` + Worker + MailKit + قوالب HTML + إعادة محاولة حتى 5) وربطه بـ `NotifyAsync(sendEmail)`
  - 🟩 (مبني وعليه اختبارات وحدة؛ ⚠️ لم يُجرَّب يدويًا: التسليم بملفات، الإيميل بمرفق، تحميل الطالب، 403 لغير صاحب الطلب) 7.2 المذكرات (طلب الطالب، تسليم/رفض المدرس، ملفات خاصة، إيميل بمرفقات أقل من 10 MB)
  - 🟩 (اتبنى في جلسة تانية داخل `StudentService` وبيشتغل وبدون كلمة المرور؛ اتعدّل ليستخدم قالب `WelcomeStudent` والتخطيط الموحّد) 7.3 إيميل ترحيب الطالب `WelcomeStudent` (بدون كلمة المرور)
- ⬜ 8. Dashboard والتجهيز للنشر (جارية):
  - 🟩 (اتجرّب: اللوحة والملف الشخصي والصورة و`/health`؛ التقييم المجهول بدون اسم في اللوحة) 8.1 لوحة تحكم المدرس + الملف الشخصي (بيانات، صورة) + `/health`
  - 🟩 (اتجرّب: حجب الـ API والـ Hub لمن عليه تغيير كلمة المرور وفكّه بعد التغيير، الـ Headers، السجلات بدون query string وبدون أوامر EF؛ HSTS يُتأكد منه بعد النشر) 8.2 التأمين: Serilog في ملفات يومية (30 يومًا، بدون tokens)، Security Headers + HSTS + Forwarded Headers، إجبار تغيير كلمة المرور من السيرفر (`PASSWORD_CHANGE_REQUIRED`)
  - 🟩 (اتجرّب: دخول 10 ثم 429، انضمام بالكود 5 ثم 429، شات REST وHub، `RATE_LIMITED` بـ Retry-After؛ ⚠️ لو الطلاب على شبكة واحدة ارفع `RateLimiting:LoginPerMinute`، وورا Proxy لازم الـ IP الحقيقي يوصل التطبيق) 8.3 Rate Limiting
  - 🟩 (مبني، وفحص الإعدادات عليه 18 اختبار؛ ⚠️ تجربة Production اليدوية لازم تتعمل بـ `--no-launch-profile --urls http://localhost:5299`، وحذف الـ PDF يُغطّى باختبارات 8.5) 8.4 تهيئة الإنتاج: حذف ملف PDF عند حذف/تغيير الدرس أو حذف القسم، فحص إعدادات الإنتاج عند الإقلاع (Fail-fast)، `EnableDetailedErrors` مقفول، `web.config`، حذف `DevController`، `appsettings.Production.example.json`
  - 🟩 8.5 اختبارات تكامل بـ WebApplicationFactory: 96 اختبار تمر (الصلاحيات، بوابة تغيير كلمة المرور على الـ API والـ Hub، المستوى، الانضمام والإنهاء والشهادة، التقييم المجهول، المذكرات، تنظيف PDF). الداتابيز LocalDB عبر متغير `LMS_TEST_CONNECTION`. غير مغطّى آليًا: الكويزات، الشات/Hub، إرسال الإيميل، تحميل PDF الشهادة
  - 🟩 8.6 قبل الفرونت (مكتملة): تقديم الـ Angular من نفس الموقع، مراجعة المرجع، README، اختبارات الإشعارات/المستوى/حذف الدرس (138 اختبار تكامل)، تصدير `docs/swagger.json` و`docs/routes.md` (102 مسار = الـ 101 الموثّقة + `PATCH /api/quizzes/{id}/unpublish`)، `FRONTEND_GUIDE.md` و`proxy.conf.json` لسيشن الفرونت. متبقي في الباك: ترخيص QuestPDF، تفعيل CSP بعد الفرونت
  - 🟩 8.8 بعد 8.6 (2026-12-04): هيكل الريبو `Backend/` و`Frontend/` و`docs/`، فيديو YouTube/Vimeo/Drive، CSP بوضع Report-Only، وإيقاف تتبع `appsettings.Development.json` و`App_Data` و`wwwroot/uploads` (289 اختبار وحدة و154 تكامل).
  - 🟩 8.9 التقييمات العامة للزوار (2026-12-04): `GET /api/public/reviews` (التقييمات المعلّقة، الاسم الكامل أو "طالب" للمجهول) و`GET /api/public/reviews/summary` (المتوسط على كل التقييمات)، بدون Migration، مع اختبارات تكامل (154).
  - ⬜ 8.7 النشر على MonsterASP (في الآخر بعد الفرونت، نفس الموقع فمفيش CORS) + فحوصات ما بعد النشر (HSTS، WebSocket، الخطوط والقوالب داخل الـ publish، الإيميل، IP الحقيقي)، وتفعيل CSP بعد مراجعة الـ Console، وترخيص QuestPDF
- ⬜ 9. النشر (MonsterASP.NET)

## 6) قرارات وملاحظات

- **بدون Repositories**: الخدمات تستخدم `IAppDbContext` مباشرة.
- **الأسرار** خارج Git: `appsettings.Development.json` متجاهَل، والنموذج `appsettings.Development.example.json` مرفوع.
- **الإيميل غير فريد** في Users (إيميل ولي الأمر)، لذلك الدخول بالإيميل يفشل لو طابق أكتر من حساب.
- **كلمة مرور المدرس** في الداتابيز هي اللي اتغيّرت عند التجربة، والـ Seed لا يتكرر طالما فيه مدرس.
- **المستوى الثاني** اتمسح أثناء التجربة؛ يُعاد إنشاؤه بـ `POST /api/levels` لو لزم.
- **QuestPDF** 2026.9.1 يحتاج ضبط الـ Community License قبل توليد الشهادة.
- **الفيديو**: تغيّر القرار من Bunny Stream إلى روابط **YouTube / Vimeo / Google Drive** (2026-12-04). الداتابيز تخزّن الرابط كما أُدخل في `Lessons.ContentUrl`، والـ API يحسب `embedUrl`. يوتيوب لا يدعم حماية الرابط، فأي طالب مسجّل يقدر يشاركه.
- **ملفات PDF اليتيمة**: حذف درس أو قسم أو كورس لا يحذف ملف الـ PDF من القرص حاليًا (تنظيف لاحقًا مع مرحلة 8).
- **PowerShell**: الملفات النصية تُكتب بـ here-string `@' ... '@ | Set-Content` وليس لصقًا مباشرًا.

## 7) أوامر مفيدة

```powershell
dotnet build
dotnet ef migrations add <Name> -p src/LmsPlatform.Infrastructure -s src/LmsPlatform.API
dotnet ef database update -p src/LmsPlatform.Infrastructure -s src/LmsPlatform.API
dotnet run --project src/LmsPlatform.API
git add . ; git commit -m "feat: ..." ; git push
```
