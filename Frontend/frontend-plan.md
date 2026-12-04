# خطة الفرونت إند — LmsPlatform (منصة كورسات المدرس)

**Stack:** Angular (Standalone + Signals + OnPush) · PrimeNG · ngx-translate (عربي RTL افتراضي) · `@microsoft/signalr` · Chart.js · Angular CDK (سحب وإفلات).
**المصادر:** `docs/swagger.json` (الأنواع الملزِمة) + `FRONTEND_GUIDE.md` (التدفقات والأخطاء والوقت الفعلي) + `teacher-platform-spec.pdf` (الشاشات).
**التتبع:** ⬜ = لم يُنجز، وعند الانتهاء استبدله بـ 🟩. البحث عن `⬜` يعرض المتبقي.

## قرارات ثابتة

- **Same-Origin:** الـ Angular يُبنى داخل `wwwroot` للـ API، فكل الروابط نسبية (`/api` `/hubs/app` `/uploads`) بلا CORS ولا `apiUrl`. في التطوير: `ng serve --proxy-config proxy.conf.json` (الباك على `http://localhost:5206`).
- **عميل الـ API** يُولَّد من `swagger.json` (مثلًا `ng-openapi-gen`) داخل `core/api/` ولا يُعدَّل يدويًا؛ يُعاد توليده عند أي تغيير في الباك.
- **الدخول:** الطالب يُوجَّه إلى `/student/home` (الـ API فيه `home`)، والمدرس إلى `/teacher/dashboard`. الإشعارات والملف الشخصي مساران لكل دور (`/teacher/...` و`/student/...`) على نفس الصفحة، ليبقى كل دور داخل Layout الخاص به.
- الـ Guards للتجربة فقط، **السيرفر هو الحَكَم**. المسارات تطابق جدول روابط الإشعارات (القسم 4) حرفيًا.

---

## 1) الهيكل

```text
⬜ web/
├── ⬜ package.json   # سكربتات: api:gen · build:prod · deploy:copy
├── ⬜ angular.json
├── ⬜ proxy.conf.json   # جاهز: /api و/uploads و/hubs(ws) ← http://localhost:5206
├── openapi/
│   └── ⬜ swagger.json   # نسخة من docs/swagger.json (المصدر الملزِم للأنواع)
├── src/
│   ├── ⬜ main.ts
│   ├── ⬜ index.html
│   ├── styles/
│   │   ├── ⬜ styles.scss
│   │   ├── ⬜ _tokens.scss   # ألوان/مسافات/خطوط
│   │   └── ⬜ _rtl.scss
│   ├── assets/
│   │   └── i18n/
│   │       ├── ⬜ ar.json
│   │       └── ⬜ en.json
│   └── app/
│       ├── ⬜ app.config.ts   # Router + HttpClient + interceptors + ngx-translate + PrimeNG
│       ├── ⬜ app.routes.ts
│       ├── ⬜ app.component.ts
│       ├── core/
│       │   ├── api/   # مولَّد من swagger (لا يُعدَّل يدويًا)
│       │   ├── api-extra/
│       │   │   └── ⬜ manual-types.ts   # unread-count · seen-all · avatar · رفع الغلاف/PDF
│       │   ├── auth/
│       │   │   ├── ⬜ token.store.ts   # access في الذاكرة + refresh في localStorage
│       │   │   ├── ⬜ auth.service.ts   # login · refresh single-flight · logout · me · change-password
│       │   │   └── ⬜ session-sync.ts   # BroadcastChannel/storage بين التبويبات
│       │   ├── guards/
│       │   │   ├── ⬜ auth.guard.ts
│       │   │   ├── ⬜ role.guard.ts
│       │   │   └── ⬜ must-change-password.guard.ts
│       │   ├── interceptors/
│       │   │   ├── ⬜ auth.interceptor.ts   # Bearer + 401 → refresh مرة واحدة → إعادة
│       │   │   └── ⬜ error.interceptor.ts   # code → رسالة/تحويل/عدّاد
│       │   ├── realtime/
│       │   │   ├── ⬜ realtime.service.ts   # /hubs/app + reconnect + refetch
│       │   │   ├── ⬜ notification.store.ts
│       │   │   ├── ⬜ chat.store.ts
│       │   │   └── ⬜ presence.store.ts
│       │   ├── services/
│       │   │   ├── ⬜ file.service.ts   # blob + Content-Disposition + revokeObjectURL
│       │   │   ├── ⬜ toast.service.ts
│       │   │   ├── ⬜ lang.service.ts   # ar/en + dir
│       │   │   ├── ⬜ clock-skew.service.ts   # فرق الساعة لمؤقّت الكويز
│       │   │   └── ⬜ review-prompt.service.ts
│       │   └── utils/
│       │       ├── ⬜ error-mapper.ts   # code → مفتاح i18n
│       │       ├── ⬜ form-errors.ts   # errors{field} → FormControl
│       │       └── ⬜ date.utils.ts   # UTC → Africa/Cairo
│       ├── shared/
│       │   ├── ui/
│       │   │   ├── ⬜ data-table.component.ts
│       │   │   ├── ⬜ confirm-dialog.component.ts
│       │   │   ├── ⬜ empty-state.component.ts
│       │   │   ├── ⬜ skeleton.component.ts
│       │   │   ├── ⬜ page-header.component.ts
│       │   │   ├── ⬜ status-badge.component.ts
│       │   │   ├── ⬜ star-rating.component.ts
│       │   │   ├── ⬜ file-upload.component.ts   # فحص النوع والحجم قبل الرفع
│       │   │   ├── ⬜ pdf-viewer.component.ts   # blob → عرض
│       │   │   ├── ⬜ countdown.component.ts   # عدّاد تنازلي (قفل الكود/المؤقّت)
│       │   │   ├── ⬜ avatar.component.ts
│       │   │   └── ⬜ chart-card.component.ts
│       │   ├── chat/
│       │   │   ├── ⬜ chat-thread.component.ts   # مشترك بين المدرس والطالب
│       │   │   └── ⬜ message-bubble.component.ts
│       │   └── pipes/
│       │       ├── ⬜ cairo-date.pipe.ts
│       │       └── ⬜ file-size.pipe.ts
│       ├── layout/
│       │   ├── ⬜ teacher-layout.component.ts
│       │   ├── ⬜ student-layout.component.ts
│       │   ├── ⬜ topbar.component.ts
│       │   ├── ⬜ sidebar.component.ts
│       │   ├── ⬜ notification-bell.component.ts
│       │   └── ⬜ chat-badge.component.ts
│       └── features/
│           ├── auth/
│           │   ├── ⬜ login.page.ts
│           │   ├── ⬜ change-password.page.ts
│           │   └── ⬜ verify-certificate.page.ts   # عام /verify/:number
│           ├── errors/
│           │   ├── ⬜ forbidden.page.ts
│           │   └── ⬜ not-found.page.ts
│           ├── notifications/
│           │   └── ⬜ notifications.page.ts   # يُستخدم تحت المدرس والطالب
│           ├── profile/
│           │   └── ⬜ profile.page.ts   # مشترك (الإيميل للمدرس فقط)
│           ├── teacher/
│           │   ├── dashboard/
│           │   │   └── ⬜ dashboard.page.ts
│           │   ├── students/
│           │   │   ├── ⬜ students-list.page.ts
│           │   │   ├── ⬜ student-form.page.ts
│           │   │   ├── ⬜ student-details.page.ts
│           │   │   ├── ⬜ reset-password.dialog.ts
│           │   │   └── ⬜ change-level.dialog.ts
│           │   ├── levels/
│           │   │   └── ⬜ levels.page.ts
│           │   ├── courses/
│           │   │   ├── ⬜ courses-list.page.ts
│           │   │   ├── ⬜ course-builder.page.ts   # Tabs عبر ?tab=
│           │   │   ├── tabs/
│           │   │   │   ├── ⬜ course-info.tab.ts
│           │   │   │   ├── ⬜ course-curriculum.tab.ts
│           │   │   │   ├── ⬜ course-quizzes.tab.ts
│           │   │   │   ├── ⬜ course-students.tab.ts
│           │   │   │   ├── ⬜ course-reviews.tab.ts
│           │   │   │   └── ⬜ course-settings.tab.ts   # كود الدخول + الشهادة + النشر
│           │   │   ├── ⬜ access-code.card.ts
│           │   │   ├── ⬜ section.dialog.ts
│           │   │   └── ⬜ lesson.dialog.ts   # Video · Pdf · Text
│           │   ├── quizzes/
│           │   │   ├── ⬜ quiz-builder.page.ts
│           │   │   ├── ⬜ question-editor.component.ts
│           │   │   └── ⬜ quiz-results.page.ts
│           │   ├── chat/
│           │   │   └── ⬜ teacher-chat.page.ts   # ?student=
│           │   ├── notes/
│           │   │   ├── ⬜ notes-requests.page.ts
│           │   │   └── ⬜ deliver-note.dialog.ts
│           │   ├── certificates/
│           │   │   └── ⬜ teacher-certificates.page.ts
│           │   └── reviews/
│           │       └── ⬜ reviews.page.ts
│           └── student/
│               ├── home/
│               │   └── ⬜ home.page.ts
│               ├── explore/
│               │   ├── ⬜ explore.page.ts
│               │   └── ⬜ join-code.dialog.ts
│               ├── course-details/
│               │   └── ⬜ course-details.page.ts
│               ├── learn/
│               │   ├── ⬜ learn.page.ts
│               │   ├── ⬜ curriculum-sidebar.component.ts
│               │   ├── ⬜ video-lesson.component.ts
│               │   ├── ⬜ pdf-lesson.component.ts
│               │   └── ⬜ text-lesson.component.ts
│               ├── quiz/
│               │   ├── ⬜ quiz-take.page.ts
│               │   └── ⬜ quiz-result.page.ts
│               ├── my-courses/
│               │   └── ⬜ my-courses.page.ts
│               ├── notes/
│               │   └── ⬜ student-notes.page.ts
│               ├── certificates/
│               │   └── ⬜ student-certificates.page.ts
│               ├── review/
│               │   ├── ⬜ course-review.page.ts
│               │   └── ⬜ review-prompt.dialog.ts
│               └── chat/
│                   └── ⬜ student-chat.page.ts
└── tests/   # اختبارات وحدة بجانب الملفات (*.spec.ts)
```

## 2) المراحل

- ⬜ **F1. الأساس** — إنشاء مشروع Angular + PrimeNG + ngx-translate (عربي RTL افتراضي) + الـ Tokens والـ Theme + `proxy.conf.json` + توليد عميل الـ API من `swagger.json` + `app.routes.ts` والهيكل + الـ Layouts الفارغة
- ⬜ **F2. الجلسات والدخول** — `TokenStore` + `AuthService` (Single-flight Refresh) + `session-sync` + Interceptors + Guards + صفحات `login` و`change-password` و`403/404` + توجيه الدور
- ⬜ **F3. المدرس: اللوحة والطلاب والمستويات** — Dashboard + Levels + Students (قائمة، إنشاء/تعديل، تفاصيل، تغيير المستوى، تفعيل/تعطيل، إعادة تعيين كلمة المرور)
- ⬜ **F4. المدرس: الكورسات** — My Courses + Course Builder (البيانات، المنهج بسحب وإفلات، الدروس Video/Pdf/Text، الغلاف، الإعدادات، كود الدخول، الطلاب) + النشر
- ⬜ **F5. الطالب: الاستكشاف والتعلّم** — Home + Explore + الانضمام بالكود + تفاصيل الكورس + كورساتي + مشغّل الكورس (فيديو/PDF/نص) وحفظ التقدّم
- ⬜ **F6. الاختبارات** — Quiz Builder + النتائج للمدرس، وحل الاختبار بالمؤقّت وصفحة النتيجة للطالب
- ⬜ **F7. الشهادات والتقييمات** — شهادات الطالب (استلام/تحميل) + نموذج التقييم + شهادات المدرس + صفحة التقييمات + صفحة التحقق العامة `/verify/:number`
- ⬜ **F8. الوقت الفعلي** — `RealtimeService` + `NotificationStore` + الجرس والـ Toasts + صفحة الإشعارات + `ChatStore` + شات المدرس والطالب + شارات غير المقروء
- ⬜ **F9. المذكرات** — طلب المذكرة وسجلها وتحميل ملفاتها للطالب، وطلبات المذكرات والتسليم/الرفض للمدرس
- ⬜ **F10. الصقل والتسليم** — حالات Loading/Empty/Error + الاستجابة للموبايل + إكمال الترجمة + اختبارات الوحدة + Build الإنتاج ونسخه إلى `wwwroot` + فحوصات ما بعد النشر

## 3) الصفحات (Routes + API + السلوك)

> الحماية: بدون = عام · `A` = مسجّل · `T` = مدرس · `S` = طالب. ⭐ = مسار مرتبط بـ `actionUrl` لإشعار/إيميل ولازم يطابق حرفيًا.

### عام

- ⬜ **`/login`** — تسجيل الدخول بـ userName **أو** إيميل (بدون Authorization). التوجيه: `mustChangePassword` ← `/change-password`، وإلا حسب `role` (مدرس ← `/teacher/dashboard`، طالب ← `/student/home`). أخطاء: `INVALID_CREDENTIALS` · `ACCOUNT_DISABLED` · `ACCOUNT_LOCKED` · `RATE_LIMITED`  
  API: `POST /auth/login`
- ⬜ **`/change-password`** [A] — تغيير كلمة المرور (يُستخدم أيضًا للإجبار). الرد `LoginResponse` جديد ← خزّن التوكنات ثم وجّه حسب الدور  
  API: `POST /auth/change-password`
- ⬜ **`/verify/:number ⭐`** — صفحة عامة: صالحة (اسم الطالب/الكورس/التاريخ) أو `404` ← "شهادة غير صحيحة/غير مستلَمة"  
  API: `GET /certificates/verify/{number}`
- ⬜ **`/403 · /404`** — صفحات أخطاء  
  API: `—`

### المدرس

- ⬜ **`/teacher/dashboard`** [T] — كروت (students, courses, publishedCourses, enrollments, certificatesClaimed, pendingNotes, unreadMessages, newReviews, averageRating) + رسم `enrollmentsLast30Days` (التاريخ `yyyy-MM-dd` يوم UTC) + `studentsPerLevel` + `topCourses` + أحدث (تسجيلات/شهادات/تقييمات)  
  API: `GET /teacher/dashboard`
- ⬜ **`/teacher/students`** [T] — جدول بالبحث وفلتر المستوى والحالة وترقيم الصفحات. إجراءات: تعديل، تغيير المستوى، تفعيل/تعطيل `{isActive}`، إعادة تعيين كلمة المرور `{newPassword}`، حذف (تأكيد)، فتح الشات `/teacher/chat?student={id}`  
  API: `GET/DELETE /students · PATCH …/level · …/status · POST …/reset-password`
- ⬜ **`/teacher/students/new · /:id/edit`** [T] — fullName · userName · email (خطأ "هل تقصد ...؟" يظهر تحت الحقل) · phone · password (مولّد) · levelId · sendWelcomeEmail. `USERNAME_TAKEN` تحت الحقل  
  API: `POST/PUT /students`
- ⬜ **`/teacher/students/:id`** [T] — بيانات + كورسات وتقدّم + نتائج اختبارات + شهادات  
  API: `GET /students/{id}`
- ⬜ **`/teacher/levels`** [T] — قائمة (مع `includeInactive`) + إضافة/تعديل/تعطيل/حذف (`LEVEL_IN_USE`)  
  API: `GET/POST /levels · PUT/DELETE /levels/{id}`
- ⬜ **`/teacher/courses`** [T] — كروت: غلاف، عنوان، مستوى، عدد الدروس/الطلاب، الحالة، متوسط التقييم، **`accessCode` بصيغة XXXX-XXXX مع زر نسخ**؛ فلاتر وبحث  
  API: `GET /courses`
- ⬜ **`/teacher/courses/new · /:id?tab= ⭐`** [T] — Builder بتبويبات `info | curriculum | quizzes | students | reviews | settings`. **info**: بيانات + رفع الغلاف (أعد جلب الكورس بعد الرفع). **curriculum**: أقسام/دروس بسحب وإفلات وحفظ الترتيب؛ درس Video (رابط https Bunny)، Pdf (أنشئ بنوع Pdf ثم ارفع الملف، معاينة بـ blob)، Text (محرر HTML). **quizzes**: قائمة + إنشاء. **students**: `certificateStatus`/`completedAt` قد يكونان `null`. **settings**: كود الدخول (نسخ + تجديد بتأكيد + إرساله في الشات) + `certificateEnabled` + `reviewRequiredForCertificate` + نشر/إلغاء (يتطلب درسًا)  
  API: `POST/GET/PUT/DELETE /courses · PATCH …/publish · …/unpublish · …/settings · POST …/access-code/regenerate · …/thumbnail · GET …/students · /sections · /lessons`
- ⬜ **`/teacher/quizzes/:id`** [T] — إعدادات الكويز + محرر الأسئلة بقواعد كل نوع (Single: 2+ وصحيح واحد · Multiple: 3+ وصحيح أو أكثر · TrueFalse: اثنان وصحيح واحد، أخطاء `errors.options`) + ترتيب + نشر/إلغاء. بعد وجود محاولات: تعطيل تغيير النوع/الدرجة/الاختيارات (`QUIZ_HAS_ATTEMPTS`) والسماح بالنصوص فقط **مع إرسال `id` لكل اختيار**  
  API: `POST /courses/{id}/quizzes · GET/PUT/DELETE /quizzes/{id} · PATCH …/publish · …/unpublish · /questions`
- ⬜ **`/teacher/quizzes/:id/results`** [T] — جدول المحاولات + المتوسط ونسبة النجاح  
  API: `GET /quizzes/{id}/attempts`
- ⬜ **`/teacher/chat?student= ⭐`** [T] — عمودان: المحادثات (بحث، غير مقروء، متصل) + المحادثة. لو `?student=` ← افتح/أنشئ المحادثة  
  API: `GET /chat/conversations · POST /chat/conversations/with/{studentId} · Hub`
- ⬜ **`/teacher/notes ⭐`** [T] — طلبات المذكرات بفلتر الحالة، تفاصيل، **تسليم** (حتى 5 ملفات pdf/docx/pptx/zip/jpg/png، 25MB للملف، 30MB للإجمالي + رد) أو **رفض**  
  API: `GET /teacher/notes · POST …/{id}/deliver · PATCH …/{id}/reject`
- ⬜ **`/teacher/certificates ⭐`** [T] — من أنهى ومن استلم، فلاتر بالكورس/الطالب/الحالة/التاريخ  
  API: `GET /teacher/certificates`
- ⬜ **`/teacher/reviews ⭐`** [T] — متوسط، عدد، نسبة التوصية، متوسط المحتوى/الشرح، توزيع النجوم، اتجاه شهري، قائمة بفلاتر (courseId, rating, hasComment, unseenOnly, from, to)، "ما أعجبني/يحتاج تحسين"، `student: null` للمجهول، تعليم مقروء/الكل  
  API: `GET /teacher/reviews · …/summary · PATCH …/{id}/seen · POST …/seen-all`
- ⬜ **`/teacher/notifications · /teacher/profile`** [T] — نفس صفحتي الإشعارات والملف (الإيميل قابل للتعديل للمدرس فقط)  
  API: `/notifications · /profile`

### الطالب

- ⬜ **`/student/home`** [S] — آخر كورس، شهادات متاحة، تقييمات معلّقة، غير المقروء  
  API: `GET /student/home`
- ⬜ **`/student/explore`** [S] — كروت كورسات المستوى فقط (12 في الصفحة) مع 🔒/شارة "مسجّل"/التقدّم + بحث + زر **انضم بكود**  
  API: `GET /student/explore · POST /student/courses/join`
- ⬜ **`/student/courses/:id`** [S] — تفاصيل (عناوين فقط) + حقل كود الدخول (لأول مرة) أو زر متابعة. `INVALID_ACCESS_CODE` + `attemptsLeft`، `ACCESS_CODE_LOCKED` + عدّاد من `retryAfterSeconds`، `LEVEL_MISMATCH`، `COURSE_NOT_PUBLISHED`  
  API: `GET /student/courses/{id} · POST …/enroll`
- ⬜ **`/student/learn/:courseId`** [S] — مشغّل: منهج جانبي مع علامات الإكمال، يبدأ من `resumeLessonId`، Video (iframe بعد `DomSanitizer`)، Pdf (blob)، Text (`[innerHTML]`)، حفظ الموضع كل ~10ث وعند الإيقاف (Video فقط، 0..86400)، `complete` (آمن للتكرار)، عند `courseCompleted` ← نافذة التقييم  
  API: `GET …/learn · POST …/lessons/{id}/complete · PUT …/lessons/{id}/position · GET /student/lessons/{id}/file`
- ⬜ **`/student/quizzes/:id`** [S] — شاشة البدء (المحاولات المتبقية، `openAttemptId` لاستكمال المفتوحة) ثم الأسئلة بمؤقّت من `endsAt` مصحَّح بفرق الساعة، تسليم تلقائي عند `endsAt`  
  API: `GET /student/quizzes/{id} · POST …/start · POST /student/attempts/{id}/submit`
- ⬜ **`/student/attempts/:id`** [S] — النتيجة (نسبة، نجاح/رسوب)، المراجعة فقط لو `review` موجود  
  API: `GET /student/attempts/{id}`
- ⬜ **`/student/my-courses`** [S] — الكورسات المسجَّل فيها بالتقدّم والحالة + زر "قيّم الكورس" للمنتهي  
  API: `GET /student/my-courses · GET /student/reviews/pending`
- ⬜ **`/student/notes ⭐`** [S] — نموذج طلب (كورس مسجَّل فيه + ملاحظة) + سجل الطلبات + تحميل الملفات بـ blob. `NOTE_ALREADY_PENDING`  
  API: `GET/POST /student/notes · GET …/files/{fileId}`
- ⬜ **`/student/certificates ⭐`** [S] — متاحة (زر **استلام**؛ لو `canClaim=false` و`needsReview=true` ← `/student/courses/{id}/review`) ومستلَمة (تحميل PDF بـ blob)  
  API: `GET /student/certificates · POST …/{id}/claim · GET …/{id}/download`
- ⬜ **`/student/courses/:id/review ⭐`** [S] — نجوم عامة + المحتوى + الشرح + ما أعجبني + ما يحتاج تحسين + توصية + مجهول. إنشاء ثم تعديل بـ PUT. `REVIEW_NOT_ALLOWED` · `REVIEW_ALREADY_EXISTS`  
  API: `GET/POST/PUT /student/courses/{id}/review`
- ⬜ **`/student/chat ⭐`** [S] — محادثة واحدة مع المدرس (تُنشأ تلقائيًا)  
  API: `GET /chat/conversation · الرسائل + Hub`
- ⬜ **`/student/notifications · /student/profile`** [S] — الإشعارات + الملف (الإيميل للعرض فقط) + الأفاتار + تغيير كلمة المرور  
  API: `/notifications · /profile · /profile/avatar`

## 4) روابط الإشعارات والإيميل (يجب أن تكون Routes موجودة بالظبط)

- ⬜ طالب انضم لكورس ← مدرس: `/teacher/courses/{courseId}?tab=students`
- ⬜ رسالة شات من طالب ← مدرس: `/teacher/chat?student={studentId}`
- ⬜ رد المدرس في الشات ← طالب: `/student/chat`
- ⬜ طلب مذكرة ← مدرس: `/teacher/notes`
- ⬜ تسليم/رفض مذكرة ← طالب: `/student/notes`
- ⬜ الشهادة جاهزة ← طالب: `/student/certificates`
- ⬜ طلب تقييم ← طالب: `/student/courses/{courseId}/review`
- ⬜ تقييم جديد ← مدرس: `/teacher/reviews`
- ⬜ استلام شهادة ← مدرس: `/teacher/certificates`
- ⬜ إيميل الترحيب ← طالب: `/login`
- ⬜ رابط QR الشهادة ← عام: `/verify/{certificateNumber}`

## 5) النواة (Core) — سلوكيات مطلوبة

### الجلسات

- ⬜ `login`/`refresh` بدون `Authorization`. Access Token في الذاكرة، Refresh في `localStorage`.
- ⬜ تجديد **Single-flight** (طلب واحد والباقي ينتظر)، قبل الانتهاء بدقيقة أو عند أول `401`؛ يُعاد الطلب **مرة واحدة** فقط؛ فشل التجديد ← مسح الجلسة و`/login` بدون Loop.
- ⬜ حفظ الـ Refresh Token الجديد فورًا (Rotation)، ومزامنة التبويبات (`BroadcastChannel`/`storage`) كي لا يجدّد تبويبان بنفس التوكن.
- ⬜ الخروج: `POST /auth/logout` ثم مسح التخزين وإغلاق الـ Hub.
- ⬜ `403` + `PASSWORD_CHANGE_REQUIRED` ← `/change-password`، و`mustChangePasswordGuard` على كل المسارات، ولا اتصال بالـ Hub قبل التغيير.
- ⬜ `401`/`403` من فحص الدور قد تكون **بدون body**، و`204` بدون body: لا تحلل body فاضي ولا تفترض `code`.

### الأخطاء

- ⬜ `error.interceptor`: `code` ← مفتاح `errors.<CODE>` في الترجمة (وإلا `title` من السيرفر)، والمنطق على `code` لا على النص.
- ⬜ `VALIDATION_ERROR` ← `errors{field}` على الـ FormControls (مفاتيح camelCase) عبر `form-errors.ts`.
- ⬜ `RATE_LIMITED` و`ACCESS_CODE_LOCKED` ← عدّاد من `retryAfterSeconds` (أو Header `Retry-After`). `INVALID_ACCESS_CODE` ← `attemptsLeft`.
- ⬜ `REVIEW_REQUIRED` ← توجيه لصفحة التقييم. `FILE_TOO_LARGE` (413) قد يأتي بدون body ← رسالة من الواجهة. باقي الأكواد: Toast.

### الملفات

- ⬜ `/uploads/...` (غلاف/أفاتار) عام: استخدمه مباشرة في `<img>`.
- ⬜ الملفات المحمية (PDF الدرس، مرفق الشات، ملف المذكرة، PDF الشهادة) بـ `HttpClient` `responseType: blob` + `URL.createObjectURL` + `revokeObjectURL`، واسم الملف من `Content-Disposition` (`observe: response`).
- ⬜ فحص النوع والحجم قبل الرفع: غلاف jpg/png/webp 2MB · أفاتار 1MB · PDF الدرس 20MB · مرفق شات jpg/png/webp/pdf 10MB · مذكرة حتى 5 ملفات 25MB للملف و30MB إجمالي. بعد رفع الغلاف/PDF أعد جلب الكورس/الدرس.

### الوقت الفعلي

- ⬜ `RealtimeService`: `/hubs/app`، `accessTokenFactory` يرجّع أحدث توكن، `withAutomaticReconnect([0,2000,5000,10000,30000])` + إعادة `start()` يدويًا بتأخير متزايد عند `onclose`.
- ⬜ بعد **كل** إعادة اتصال: اجلب بـ REST الرسائل غير المقروءة و`unread-count` وآخر الإشعارات.
- ⬜ `SendMessage` يرجّع `ChatMessageDto` ← أضفه للمحادثة من الرد (المرسِل لا يستقبل `ReceiveMessage` لرسالته). احتياط REST عند انقطاع الـ Hub. `HubException` بصيغة `CODE: نص`.
- ⬜ `Typing`: `true` كل 2–3 ثوانٍ كحد أقصى و`false` عند الإرسال/فقدان التركيز، وإخفاء المؤشر بعد ~5 ثوانٍ لو لم يصل `false`.
- ⬜ الأحداث: `ReceiveMessage` · `MessagesRead` · `UserTyping` · `ReceiveNotification` (جرس + Toast + `actionUrl`) · `UnreadCountChanged` (كل التبويبات) · `PresenceChanged`.
- ⬜ حدود الشات: 30 رسالة/دقيقة (REST والـ Hub) ← تعامل مع `RATE_LIMITED`.

### أخرى

- ⬜ التواريخ UTC ← عرض بتوقيت `Africa/Cairo` (ما عدا `enrollmentsLast30Days[].date` يوم UTC نصي).
- ⬜ مؤقّت الكويز: فرق الساعة من ترويسة `Date` في رد `start`؛ السيرفر يقبل التسليم حتى 30 ثانية بعد `endsAt`.
- ⬜ أنواع الردود الناقصة من Swagger تُكتب يدويًا: `{count}` لـ unread-count (الإشعارات والشات) · `{marked}` لـ seen-all · `{avatarUrl}` للأفاتار.
- ⬜ الـ `accessCode` يظهر في أنواع المدرس فقط، ولا يوجد في أي نوع للطالب.
- ⬜ الترجمة: `ar` افتراضي (`dir=rtl`) و`en` (`dir=ltr`)، حفظ الاختيار، مفاتيح منظمة: `common.* · errors.<CODE> · auth.* · teacher.* · student.* · chat.* · notifications.*`.

## 6) الاختبارات والتسليم

- ⬜ اختبارات وحدة: `auth.interceptor` (Single-flight + إعادة مرة واحدة)، الـ Guards، `error-mapper`/`form-errors`، `clock-skew`، `notification.store` و`chat.store`.
- ⬜ سكربت `deploy:copy`: `ng build --configuration production` ثم نسخ `dist/<app>/browser` إلى `src/LmsPlatform.API/wwwroot` (مع إبقاء `uploads`).
- ⬜ فحص يدوي بعد البناء: Deep Link + Refresh (لا 404) · الـ WebSocket بحالة 101 · تجديد التوكن بتبويبين · PDF الدرس والشهادة والمذكرة بـ blob · الشات اللحظي بنافذتين · فتح كل الـ 11 رابطًا من القسم 4 · الموبايل (375px) · عربي/إنجليزي بدون Refresh.
- ⬜ تثبيت CSP بعد اكتمال الفرونت (متبقي من الباك).
