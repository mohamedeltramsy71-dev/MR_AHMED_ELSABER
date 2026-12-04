# دليل ربط الفرونت (Angular) بالباك إند LmsPlatform

> **المصدر الملزِم** لأشكال الطلبات والردود: `docs/swagger.json` (وفهرس المسارات `docs/routes.md`).
> هذا الدليل يغطي ما **لا** يظهر في Swagger: التدفقات، الأخطاء، الوقت الفعلي، الملفات، والمسارات التي لازم تتطابق مع روابط الإشعارات.
> متطلبات الواجهة نفسها (الشاشات والتصميم) في وثيقة المتطلبات `teacher-platform-spec.pdf`.

---

## 1) الأساسيات

- **أصل واحد (Same-Origin):** الـ Angular يُقدَّم من نفس موقع الـ API (`wwwroot`)، فكل الروابط **نسبية**: `/api/...` و`/hubs/app` و`/uploads/...`. لا CORS ولا `apiUrl` في `environment`.
- **التطوير:** `ng serve --proxy-config proxy.conf.json` (الملف جاهز: بيمرّر `/api` و`/uploads` و`/hubs` مع `ws: true` إلى `http://localhost:5206`).
  تشغيل الباك: `dotnet run --project src/LmsPlatform.API` ، وSwagger على `http://localhost:5206/swagger`.
- **JSON:** `camelCase`. الـ **Enums نصوص** في الاتجاهين (مثل `"lessonType": "Video"`).
- **التواريخ:** ISO 8601 بتوقيت **UTC** (آخرها `Z`). حوّلها للتوقيت المحلي (Africa/Cairo) وقت العرض. استثناء: `enrollmentsLast30Days[].date` نص `yyyy-MM-dd` (يوم UTC).
- **الأرقام العشرية** (الدرجات، النسب) أرقام عادية في JSON.
- **الترقيم:** `?page=1&pageSize=20` ← `{ items, total, page, pageSize }`. الحد الأقصى 100. الافتراضي 20 (و12 في Explore).
- **أسماء الـ Query Parameters** غير حساسة لحالة الأحرف (Swagger يعرض بعضها `Page`/`PageSize` والاتنين يشتغلوا).
- **النجاح = أي 2xx.** Swagger يعرض `200` لكل شيء، لكن الفعلي: الإنشاء غالبًا `201` مع body، وكثير من `PATCH`/`PUT`/`DELETE` يرجع `204` **بدون body** (لا تحلل body على 204).
- **ردود بدون Schema في Swagger** (اكتب أنواعها يدويًا):
  - `GET /api/notifications/unread-count` و`GET /api/chat/unread-count` ← `{ count: number }`
  - `POST /api/teacher/reviews/seen-all` ← `{ marked: number }`
  - `POST /api/profile/avatar` ← `{ avatarUrl: string }`
  - رفع غلاف الكورس و`POST /api/lessons/{id}/file`: بعد الرفع أعد جلب الكورس/الدرس بدل الاعتماد على الرد.
- **IDs:** `NotificationDto.id` و`ChatMessageDto.id` من نوع `int64` (آمنة في JS). الباقي `int32`.
- **الرسائل بالعربي:** `title` في الأخطاء عادة نص عربي جاهز للعرض، لكن **منطق الواجهة يعتمد على `code`** لا على النص.

---

## 2) الدخول والجلسات

- `POST /api/auth/login` `{ userName, password }` ← `{ accessToken, refreshToken, expiresAt, user }`.
  `userName` يقبل اسم المستخدم (غير حساس لحالة الأحرف) أو الإيميل (لو مش مشترك بين أكتر من حساب).
- `user`: `{ id, fullName, userName, email, role: "Teacher"|"Student", levelId, levelName, mustChangePassword, avatarUrl }`.
- **عمر التوكن:** Access ≈ 30 دقيقة (`expiresAt`)، Refresh ≈ 14 يومًا. جدّد قبل الانتهاء بدقيقة تقريبًا أو عند أول `401`.
- **Refresh بـ Rotation:** كل `POST /api/auth/refresh` `{ refreshToken }` يرجّع `refreshToken` **جديد** ويُبطل القديم. لو استُخدم نفس الـ Refresh Token مرتين قد تُسحب الجلسة. لذلك:
  - نفّذ التجديد كـ **Single-flight** (طلب واحد في الوقت، والباقي ينتظر نتيجته).
  - خزّن الـ Refresh Token الجديد فورًا. ولو فيه أكتر من تبويب، نسّق بينهم (`BroadcastChannel` أو `storage` event) كي لا يجدّد تبويبان بنفس التوكن.
- **Interceptor:** أضف `Authorization: Bearer <accessToken>`. عند `401` جرّب التجديد **مرة واحدة** ثم أعد الطلب. لو فشل التجديد (401) ← امسح الجلسة وروح لـ `/login`. لا تدخل في Loop.
- **الخروج:** `POST /api/auth/logout` `{ refreshToken }` ثم امسح التخزين وأغلق الـ Hub.
- **`mustChangePassword`:**
  - لو `true` بعد الدخول ← وجّه لشاشة تغيير كلمة المرور فورًا.
  - السيرفر **يحجب كل شيء** غير `change-password` و`me` و`logout` و`refresh` بـ `403` + `code: "PASSWORD_CHANGE_REQUIRED"` (والاتصال بالـ Hub مرفوض كمان). اعمل Guard وInterceptor يتعاملوا مع الكود ده.
  - `POST /api/auth/change-password` `{ currentPassword, newPassword }` يرجّع `LoginResponse` **جديد** (بدون القيد) ← خزّن توكناته.
- **الأدوار:** وجّه حسب `user.role`. الـ Guards للتجربة فقط، والسيرفر هو الحَكَم (`403`).
- **التخزين:** Access Token في الذاكرة (أو `sessionStorage`)، وRefresh Token في `localStorage`. الصفحة العامة `/verify/:number` لا تحتاج دخول.

---

## 3) الأخطاء

الشكل (`ProblemDetails`):

```json
{ "title": "نص عربي", "status": 400, "code": "VALIDATION_ERROR",
  "errors": { "userName": ["اسم المستخدم مستخدم بالفعل"] },
  "attemptsLeft": 3, "retryAfterSeconds": 540, "traceId": "00-..." }
```
`errors` (أخطاء الحقول، مفتاحها اسم الحقل camelCase) و`attemptsLeft` و`retryAfterSeconds` تظهر حسب الحالة.

> **انتبه:** ردود `401` من التحقق من التوكن و`403` من فحص الدور (مثل طالب على مسار المدرس) **بدون body**. تعامل مع body فاضي ولا تفترض وجود `code`.

| الكود | HTTP | المعنى / تصرف الواجهة |
|---|---|---|
| `VALIDATION_ERROR` | 400 | أظهر `errors` تحت الحقول |
| `INVALID_CREDENTIALS` | 401 | رسالة موحّدة لا تكشف أيهما الغلط |
| `ACCOUNT_DISABLED` | 403 | الحساب معطّل |
| `ACCOUNT_LOCKED` | 403 | قُفل مؤقتًا بعد 5 محاولات فاشلة (10 دقائق) |
| `PASSWORD_CHANGE_REQUIRED` | 403 | حوّل لتغيير كلمة المرور |
| `FORBIDDEN` | 403 | ليس لك صلاحية/المورد ليس لك |
| `LEVEL_MISMATCH` | 403 | الكورس ليس من مستوى الطالب |
| `NOT_ENROLLED` | 403 | الطالب غير مسجّل في الكورس |
| `NOT_FOUND` | 404 | غير موجود |
| `INVALID_ACCESS_CODE` | 400 | كود الكورس غلط، ومعاه `attemptsLeft` |
| `ACCESS_CODE_LOCKED` | 429 | قفل 10 دقائق، ومعاه `retryAfterSeconds` (اعرض عدّاد تنازلي) |
| `RATE_LIMITED` | 429 | طلبات كثيرة، `retryAfterSeconds` + Header `Retry-After` |
| `USERNAME_TAKEN` | 409 | اسم المستخدم مستخدم (حتى لو للمحذوف) |
| `LEVEL_IN_USE` | 409 | المستوى مرتبط بطلاب/كورسات |
| `COURSE_NOT_PUBLISHED` | 409 | الكورس غير منشور |
| `ATTEMPTS_EXCEEDED` | 409 | تجاوز عدد محاولات الاختبار |
| `ATTEMPT_ALREADY_SUBMITTED` | 409 | المحاولة سُلّمت قبل كده |
| `ATTEMPT_NOT_SUBMITTED` | 409 | نتيجة محاولة لم تُسلَّم |
| `QUIZ_HAS_ATTEMPTS` | 409 | لا يُحذف/يُعدّل بنية كويز عليه محاولات (ألغِ نشره بدل الحذف) |
| `NOTE_ALREADY_PENDING` | 409 | عندك طلب مذكرة معلّق لنفس الكورس |
| `NOTE_NOT_PENDING` | 409 | الطلب اتعالج قبل كده |
| `CERT_NOT_AVAILABLE` | 409 | الشهادة لم تُستلَم بعد (التحميل للمستلَمة فقط) |
| `REVIEW_NOT_ALLOWED` | 409 | التقييم بعد إنهاء الكورس فقط |
| `REVIEW_ALREADY_EXISTS` | 409 | عندك تقييم (عدّله بـ PUT) |
| `REVIEW_REQUIRED` | 409 | لازم تقيّم قبل استلام الشهادة |
| `FILE_TOO_LARGE` | 413 | الملف أكبر من المسموح (قد يكون الـ body فاضي) |
| `FILE_TYPE_NOT_ALLOWED` | 415 | نوع الملف غير مسموح |

**حدود المعدّل:** الدخول والتجديد 10/دقيقة لكل IP، والانضمام بالكود 5/دقيقة لكل طالب، ورسائل الشات 30/دقيقة (REST والـ Hub).

---

## 4) الأنواع (Enums)

- `UserRole`: `Teacher` | `Student`
- `LessonType`: `Video` | `Pdf` | `Text`
- `QuestionType`: `SingleChoice` | `MultipleChoice` | `TrueFalse`
- `NoteStatus`: `Pending` | `Delivered` | `Rejected`
- `CertificateStatus`: `Available` | `Claimed`
- `NotificationType`: `StudentEnrolled` | `ChatMessage` | `NoteRequested` | `NoteDelivered` | `NoteRejected` | `CertificateAvailable` | `CertificateClaimed` | `AccountCreated` | `ReviewRequested` | `ReviewSubmitted`

---

## 5) الملفات

**عام (بدون توكن):** `/uploads/...` (غلاف الكورس والصورة الشخصية). استخدم الرابط كما هو في `<img>`.

**محمي (يحتاج `Authorization`)**: لا يصلح فيه `<img src>` ولا `<a href>` ولا `<iframe src>` مباشرة. اجلبه بـ `HttpClient` (`responseType: 'blob'`) ثم `URL.createObjectURL(blob)` (وأنهِ بـ `revokeObjectURL`). اسم الملف من `Content-Disposition` (اطلب `observe: 'response'`).

| ما هو | المسار | ملاحظات |
|---|---|---|
| درس PDF (طالب) | `GET /api/student/lessons/{id}/file` | هو نفسه `contentUrl` لدرس Pdf في `learn` |
| درس PDF (معاينة المدرس) | `GET /api/lessons/{id}/file` | |
| مرفق شات | `GET /api/chat/attachments/{messageId}` | هو `attachmentUrl` في الرسالة، لطرفي المحادثة فقط |
| ملف مذكرة | `GET /api/student/notes/files/{fileId}` | هو `downloadUrl`، لصاحب الطلب فقط |
| الشهادة PDF | `GET /api/student/certificates/{id}/download` | للمستلَمة فقط، وإلا `CERT_NOT_AVAILABLE` |

**الرفع (`multipart/form-data`):**

| ماذا | المسار | الحقول | الحدود |
|---|---|---|---|
| غلاف الكورس | `POST /api/courses/{id}/thumbnail` | `file` | jpg/png/webp، 2 MB |
| الصورة الشخصية | `POST /api/profile/avatar` | `file` | jpg/png/webp، 1 MB |
| PDF الدرس | `POST /api/lessons/{id}/file` | `file` | pdf، 20 MB، على درس نوعه `Pdf` |
| مرفق شات | `POST /api/chat/conversations/{id}/attachment` | `file` + `content?` | jpg/png/webp/pdf، 10 MB |
| تسليم مذكرة (المدرس) | `POST /api/teacher/notes/{id}/deliver` | `files` (متعدد، حتى 5) + `reply?` | pdf/docx/pptx/zip/jpg/png، 25 MB للملف، وإجمالي الطلب 30 MB |

**إنشاء الدروس:**
- `Video`: `contentUrl` رابط **https** من **YouTube أو Vimeo أو Google Drive** (يُرفض غيرها بـ `400`، والخطأ في `errors.contentUrl`). الرد يرجّع (في `learn` وتفاصيل الكورس وإنشاء/تعديل الدرس): `videoProvider` (`youtube` | `vimeo` | `drive`) و`videoId` و`embedUrl`. اعرض `embedUrl` في `<iframe>` بعد `DomSanitizer.bypassSecurityTrustResourceUrl`، مع `allow="accelerometer; encrypted-media; picture-in-picture; fullscreen"` و`allowfullscreen` و`referrerpolicy="strict-origin-when-cross-origin"`. لو `embedUrl` = `null` (درس قديم أو رابط غير معروف) اعرض رسالة "الفيديو غير متاح" بدل الـ iframe. لا تحلّل `contentUrl` في الفرونت ولا تبنِ رابط التضمين بنفسك.
- **حماية الفيديو:** الرابط يظهر للمسجّلين فقط، لكن يوتيوب لا يدعم روابط موقّعة، فأي طالب يقدر يشاركه. اتفق مع المدرس على فيديوهات Unlisted.
- `Pdf`: أنشئ الدرس بنوع `Pdf` (بدون `contentUrl`) ثم ارفع الملف.
- `Text`: `textContent` بـ HTML. السيرفر **ينظّفه**، فاعرضه بـ `[innerHTML]` (Angular يعقّمه كمان).

---

## 6) الوقت الفعلي (SignalR)

- **العنوان:** `/hubs/app` (نسبي). مكتبة `@microsoft/signalr`.
- **التوكن:** `withUrl('/hubs/app', { accessTokenFactory: () => currentAccessToken })` (يمشي في الـ query كـ `access_token` للـ WebSocket، والسيرفر لا يسجّله). الـ factory لازم يرجّع **أحدث** توكن (جدّد لو انتهى).
- **لا تتصل** قبل ما `mustChangePassword` يبقى `false`، وأغلق الاتصال عند الخروج.
- **إعادة الاتصال:** `withAutomaticReconnect([0, 2000, 5000, 10000, 30000])` وعند `onclose` أعد `start()` يدويًا بتأخير متزايد. **بعد كل إعادة اتصال** اجلب الفائت بـ REST (الرسائل غير المقروءة، `unread-count`، آخر الإشعارات)، لأن الأحداث وقت الانقطاع بتضيع.

**ما يستدعيه العميل (Client → Server):**

| الدالة | المعاملات | ملاحظات |
|---|---|---|
| `SendMessage` | `conversationId, content` | **ترجع الرسالة** `ChatMessageDto`. أضفها للمحادثة من الرد (المرسِل لا يستقبل `ReceiveMessage` لرسالته، ولا تبويباته التانية) |
| `MarkAsRead` | `conversationId` | يعلّم الرسائل مقروءة ويبلّغ المرسِل |
| `Typing` | `conversationId, isTyping` | أرسل `true` بحد أقصى كل 2–3 ثوانٍ و`false` عند الإرسال/فقدان التركيز |

أخطاء الدوال تيجي كـ `HubException` رسالتها `CODE: نص` (مثل `RATE_LIMITED: ...` و`FORBIDDEN: ...`).
احتياط لو الـ Hub مقطوع: `POST /api/chat/conversations/{id}/messages` `{ content }`.

**ما يستقبله العميل (Server → Client):**

| الحدث | المعاملات | الاستخدام |
|---|---|---|
| `ReceiveMessage` | `ChatMessageDto` | أضفها للمحادثة المفتوحة أو زوّد العدّاد |
| `MessagesRead` | `conversationId, readAt` | حوّل رسائلك لـ "مقروءة" |
| `UserTyping` | `conversationId, isTyping` | مؤشر "يكتب الآن" (اخفِه بعد ~5 ثوانٍ لو ما وصلش `false`) |
| `ReceiveNotification` | `NotificationDto` | الجرس + Toast، و`actionUrl` للتوجيه |
| `UnreadCountChanged` | `notifications, messages` | تحديث شارات الجرس والشات (في كل التبويبات) |
| `PresenceChanged` | `userId, isOnline` | نقطة "متصل" (وأصلها `ConversationDto.isOnline`) |

---

## 7) مسارات الواجهة اللي لازم تطابق الباك (روابط الإشعارات والإيميل)

كل إشعار فيه `actionUrl` (مسار Angular) والإيميلات بتفتح نفس المسارات، فلازم الـ Routes دي موجودة بالظبط:

| الحدث | المستلم | `actionUrl` |
|---|---|---|
| طالب انضم لكورس | مدرس | `/teacher/courses/{courseId}?tab=students` |
| رسالة شات من طالب | مدرس | `/teacher/chat?student={studentId}` |
| رد المدرس في الشات | طالب | `/student/chat` |
| طلب مذكرة | مدرس | `/teacher/notes` |
| تسليم/رفض مذكرة | طالب | `/student/notes` |
| الشهادة جاهزة | طالب | `/student/certificates` |
| طلب تقييم بعد الإنهاء | طالب | `/student/courses/{courseId}/review` |
| تقييم جديد | مدرس | `/teacher/reviews` |
| استلام شهادة | مدرس | `/teacher/certificates` |
| إيميل الترحيب | طالب | `/login` |
| رابط التحقق (QR) | عام | `/verify/{certificateNumber}` (صفحة عامة تنادي `GET /api/certificates/verify/{number}`؛ `404` لو الرقم غلط أو الشهادة غير مستلَمة) |

---

## 8) الشاشات والمسارات

### الطالب
| الشاشة | المسارات |
|---|---|
| الرئيسية | `GET /api/student/home` (`lastCourse`, `availableCertificates`, `pendingReviews`, `unreadNotifications`, `unreadMessages`) |
| استكشاف الكورسات | `GET /api/student/explore?search&page&pageSize` (كورسات **مستوى الطالب** المنشورة فقط) |
| انضم بكود | `POST /api/student/courses/join` `{ accessCode }` |
| تفاصيل كورس | `GET /api/student/courses/{id}` ← `POST /api/student/courses/{id}/enroll` `{ accessCode }` |
| كورساتي | `GET /api/student/my-courses` |
| المشغّل | `GET /api/student/courses/{id}/learn` ← `POST .../lessons/{id}/complete` و`PUT .../lessons/{id}/position` `{ seconds }` |
| الاختبار | `GET /api/student/quizzes/{id}` ← `POST .../start` ← `POST /api/student/attempts/{attemptId}/submit` ← `GET /api/student/attempts/{attemptId}` |
| الشهادات | `GET /api/student/certificates` ← `POST .../{id}/claim` ← `GET .../{id}/download` |
| التقييم | `GET/POST/PUT /api/student/courses/{id}/review` و`GET /api/student/reviews/pending` |
| المذكرات | `GET/POST /api/student/notes` |
| الشات | `GET /api/chat/conversation` ثم `GET .../conversations/{id}/messages?beforeId&take=30` + الـ Hub |
| الإشعارات | `GET /api/notifications` و`PATCH .../{id}/read` و`POST .../read-all` و`DELETE .../{id}` |
| الملف الشخصي | `GET/PUT /api/profile` و`POST /api/profile/avatar` و`POST /api/auth/change-password` |

### المدرس
| الشاشة | المسارات |
|---|---|
| لوحة التحكم | `GET /api/teacher/dashboard` |
| الطلاب | `GET/POST /api/students` و`GET/PUT/DELETE /api/students/{id}` و`PATCH .../level` و`PATCH .../status` `{ isActive }` و`POST .../reset-password` `{ newPassword }` |
| المستويات | `GET/POST /api/levels` (`includeInactive`) و`PUT/DELETE /api/levels/{id}` |
| الكورسات | `GET/POST /api/courses` و`GET/PUT/DELETE /api/courses/{id}` و`PATCH .../publish` و`.../unpublish` و`.../settings` و`POST .../access-code/regenerate` و`POST .../thumbnail` و`GET .../students` |
| الأقسام والدروس | `POST /api/courses/{id}/sections` و`PUT/DELETE /api/sections/{id}` و`PUT /api/courses/{id}/sections/reorder` و`POST /api/sections/{id}/lessons` و`PUT/DELETE /api/lessons/{id}` و`PUT /api/sections/{id}/lessons/reorder` و`POST/GET /api/lessons/{id}/file` |
| الاختبارات | `POST /api/courses/{id}/quizzes` و`GET/PUT/DELETE /api/quizzes/{id}` و`PATCH .../publish` و`.../unpublish` و`POST .../questions` و`PUT/DELETE /api/questions/{id}` و`PUT .../questions/reorder` و`GET .../attempts` |
| الشهادات | `GET /api/teacher/certificates` |
| التقييمات | `GET /api/teacher/reviews` و`GET .../summary` و`PATCH .../{id}/seen` و`POST .../seen-all` |
| المذكرات | `GET /api/teacher/notes` و`GET .../{id}` و`POST .../{id}/deliver` و`PATCH .../{id}/reject` |
| الشات | `GET /api/chat/conversations` و`POST .../with/{studentId}` + الرسائل + الـ Hub |
| الإشعارات والملف | نفس الطالب |

---

## 9) قواعد تؤثر على الواجهة

**الطلاب والكورسات**
- المدرس هو اللي ينشئ الطالب (لا تسجيل ذاتي). كلمة المرور المؤقتة يسلّمها للطالب، والطالب مجبر يغيّرها.
- إيميل الطالب بيتفحص ضد الأخطاء الإملائية الشائعة (`gamil.com` ...): الرد `VALIDATION_ERROR` على `email` برسالة "هل تقصد ...؟".
- الطالب لا يغيّر إيميله من الملف الشخصي (المدرس فقط). إرسال نفس القيمة مقبول.
- كود الكورس: المدرس يشوفه بصيغة `XXXX-XXXX` (`accessCode` في تفاصيل/قائمة الكورسات للمدرس **فقط**). الطالب لا يشوفه أبدًا، وبيكتبه بأي صيغة (حروف صغيرة/مسافات/شرطة بتتنضّف).
- بعد الانضمام (`alreadyEnrolled`) الكورس يفضل مفتوح للطالب. وتغيير مستوى الطالب لا يخفي كورساته المسجّل فيها.
- نشر الكورس يتطلب درسًا واحدًا على الأقل (`VALIDATION_ERROR`). تجديد الكود يوقف القديم للمنضمين الجدد فقط.

**التعلّم والاختبارات**
- `learn.resumeLessonId` = أول درس غير مكتمل. (انتبه: الاسم `resumeLessonId` وليس `lastLessonId`.)
- `complete` آمن للتكرار. الرد فيه `progressPercent` و`courseCompleted` و`certificateAvailable`.
- `position` لدروس `Video` فقط (0..86400 ثانية). مشغّل الـ iframe العادي لا يعطي موضع التشغيل، فاستخدم زر "أنهيت الدرس" لـ `complete`، ولا تعتمد على `position` إلا لو استخدمت YouTube IFrame API (يحتاج `https://www.youtube.com` في `script-src` بالـ CSP).
- الاختبار: `start` يرجّع **نفس المحاولة المفتوحة** لو لسه موجودة (`openAttemptId` في `GET /api/student/quizzes/{id}`). الأسئلة بدون `isCorrect`.
- **المؤقّت:** اعرض عدّاد من `endsAt`، وصحّح فرق ساعة الجهاز بمقارنة ترويسة `Date` في رد `start` بوقتك المحلي. سلّم تلقائيًا عند `endsAt`. السيرفر يقبل التسليم حتى **30 ثانية** بعده، وبعدها المحاولة تتقفل بصفر.
- السؤال متعدد الإجابات: درجة كاملة فقط لو اخترت **كل** الصح و**لا** غلط.
- `review` في نتيجة المحاولة يظهر فقط لو المدرس مفعّل `showCorrectAnswers`.
- بناء الاختبار (المدرس): `SingleChoice` اختياران على الأقل وصحيح واحد، `MultipleChoice` 3+ وصحيح واحد أو أكثر، `TrueFalse` اختياران بالظبط وصحيح واحد (الأخطاء في `errors.options`). بعد وجود محاولات: ممنوع تغيير النوع/الدرجة/الاختيارات (`QUIZ_HAS_ATTEMPTS`)، والتعديل للنصوص فقط **مع إرسال `id` لكل اختيار موجود**.

**الشهادات والتقييمات**
- الشهادة تظهر `Available` بعد الإنهاء. `canClaim: false` + `needsReview: true` يعني لازم تقييم الأول (وجّه لـ `/student/courses/{id}/review`).
- التحقق العام للمستلَمة فقط. تحميل PDF للمستلَمة فقط.
- التقييم: تقييم واحد لكل كورس (PUT للتعديل). `isAnonymous: true` ← المدرس يستلم `student: null`.
- `GET /api/courses/{id}/students`: افترض أن `certificateStatus` و`completedAt` **قد يكونان `null`** لمن لم ينهِ الكورس.

**المذكرات والشات**
- طلب واحد معلّق لكل كورس. بعد التسليم/الرفض يقدر الطالب يطلب من جديد.
- المحادثة بين المدرس وطالب واحد فقط (لا شات بين الطلاب). تُنشأ تلقائيًا عند أول رسالة (الطالب: `GET /api/chat/conversation`، والمدرس: `POST /api/chat/conversations/with/{studentId}`).

---

## 9-ب) التقييمات العامة للزوار (بدون تسجيل دخول)

| الغرض | المسار | ملاحظات |
| --- | --- | --- |
| قائمة التقييمات | `GET /api/public/reviews` | query: `courseId?` و`rating?` و`page` و`pageSize` (الافتراضي 20، الأقصى 50) ← `{ items, total, page, pageSize }`. تظهر **فقط التقييمات اللي فيها تعليق** (حتى السلبية)، الأحدث أولًا |
| الملخص | `GET /api/public/reviews/summary` | query: `courseId?` ← `count` (كل التقييمات) و`commentsCount` و`averageRating` و`avgContent` و`avgExplanation` و`recommendPercent` و`distribution{1..5}` |

- بدون `Authorization`. لا تضف التوكن ولا تعتمد على الـ interceptor لتحويل `401` إلى `/login` في هذه المسارات.
- عنصر القائمة: `id, courseId, courseTitle, rating, contentRating, explanationRating, likedText, improveText, wouldRecommend, createdAt, reviewerName`.
- `reviewerName` = الاسم الكامل، أو **"طالب"** للتقييم المجهول. لا يوجد أي معرّف للطالب في الرد.
- المتوسط والعدد محسوبان على **كل** التقييمات (بتعليق وبدونه)، والقائمة فيها المعلّقة فقط.
- تقييمات الكورسات غير المنشورة لا تظهر.
- اكتب للطالب في نموذج التقييم: "تقييمك سيظهر علنًا باسمك، أو اختر تقييمًا مجهولًا".
- لو لا توجد تقييمات: `count = 0` و`averageRating = null`.

## 10) ملاحظات عملية

- **توليد العميل:** من `docs/swagger.json` بأداة توليد (مثل `ng-openapi-gen` أو OpenAPI Generator). راجع الأداة في سيشن الفرونت. الردود الناقصة في القسم 1 اكتبها يدويًا.
- **الـ Swagger فيه أمان Bearer عام** حتى على مسارات الدخول، فتجاهل ده في الـ Interceptor (لا ترسل توكن لـ `login` و`refresh`).
- **الإنتاج:** نفس الأصل، فمفيش CORS. مسارات الـ Angular (Deep Links) بيرجّع لها السيرفر `index.html` تلقائيًا. أي `/api/...` غلط يرجّع `404` حقيقي.
- **الحسابات للتجربة (Development):** المدرس `teacher` (كلمة مرور المدرس من إعدادات `Seed` عندك). وفي الداتابيز كورس وطلاب تجريبيين.
