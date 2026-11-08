# LmsPlatform: منصة كورسات المدرّس (الباك إند)

ASP.NET Core 8 Web API بمعمارية Clean Architecture (Domain / Application / Infrastructure / API)، مع EF Core وSQL Server وSignalR وJWT.
الـ Angular يُقدَّم من نفس الموقع (`wwwroot`)، فلا حاجة لـ CORS.

المرجع التفصيلي: `backend-reference.md` (المتطلبات والـ Endpoints والجداول) و`PROGRESS.md` (حالة التنفيذ).

## المتطلبات
- .NET SDK 8 (الإصدار مثبّت في `global.json`)
- SQL Server Express أو LocalDB

## التشغيل محليًا
1. أنشئ `src/LmsPlatform.API/appsettings.Development.json` من `appsettings.Development.example.json` (الاتصال بالداتابيز، JWT، `Seed`...). الملف خارج Git.
2. أسرار الإيميل خارج الملفات:
   ```powershell
   dotnet user-secrets init --project src/LmsPlatform.API
   dotnet user-secrets set "Email:UserName" "<gmail>" --project src/LmsPlatform.API
   dotnet user-secrets set "Email:Password" "<gmail app password>" --project src/LmsPlatform.API
   ```
3. التشغيل: `dotnet run --project src/LmsPlatform.API`
   - الـ Migrations والـ Seed (المدرس والمستويات) يتنفذان تلقائيًا عند الإقلاع.
   - الرابط `http://localhost:5206`، وSwagger على `/swagger`، وصفحة اختبار الـ Hub على `/dev/hub-test.html` (التطوير فقط).
4. Migration جديدة:
   `dotnet ef migrations add <Name> -p src/LmsPlatform.Infrastructure -s src/LmsPlatform.API`

## الاختبارات
```powershell
dotnet test tests/LmsPlatform.Tests.Unit
dotnet test tests/LmsPlatform.Tests.Integration
```
اختبارات التكامل تشغّل التطبيق كاملًا على داتابيز منفصلة `LmsPlatformTestDb` (تُمسح وتُبنى في كل تشغيل، ولا تلمس داتابيز التطوير). الاتصال من متغير البيئة `LMS_TEST_CONNECTION`:
```powershell
[Environment]::SetEnvironmentVariable("LMS_TEST_CONNECTION", "Server=(localdb)\MSSQLLocalDB;Database=LmsPlatformTestDb;Trusted_Connection=True;TrustServerCertificate=True", "User")
```
اسم الداتابيز لازم يحتوي `Test` (حماية من المسح الخاطئ). SMTP معطّل أثناء الاختبارات.

## عقد الـ API للفرونت
شغّل التطبيق ثم:
```powershell
powershell -ExecutionPolicy Bypass -File scripts/export-api-contract.ps1
```
يُنتج `docs/swagger.json` و`docs/routes.md`. في تطوير Angular استخدم `proxy.conf.json` (`/api` و`/uploads` و`/hubs` مع `ws: true` إلى `http://localhost:5206`).

## الإعدادات (أهم المفاتيح)
`ConnectionStrings:Default` ، `Jwt:*` ، `Email:*` (Gmail 587 + App Password) ، `App:PublicBaseUrl` و`App:PlatformName` و`App:DefaultLanguage` ، `Storage:PublicRoot` و`Storage:PrivateRoot` ، `Seed:*` ، `RateLimiting:*` ، `CourseCode:*` ، `Video:AllowedHosts`.

## الإنتاج
- انسخ `appsettings.Production.example.json` إلى `appsettings.Production.json` على السيرفر فقط بقيم حقيقية (الملف خارج Git).
- التطبيق **لا يقلع** في غير Development لو المفاتيح غير صالحة (مفتاح JWT قصير أو افتراضي، `PublicBaseUrl` ليس https، كلمة مرور المدرس الافتراضية...)، وتظهر الأخطاء بدون قيم الأسرار.
- `web.config` مضبوط لـ IIS (WebSocket، وحد الرفع 30 MB).
- عند النشر لا تفعّل "Remove additional files at destination" ولا تمسح `App_Data` أو `wwwroot/uploads` (ملفات الطلاب).
- السجلات في `App_Data/logs` (30 يومًا) بدون توكنات.

## الأمان في سطور
JWT قصير + Refresh بـ Rotation، قفل مؤقت لمحاولات الدخول وكود الكورس، Rate Limiting (دخول، انضمام، شات)، إجبار تغيير كلمة المرور من السيرفر، ملفات خاصة خارج `wwwroot` بصلاحية وملكية، تنظيف HTML، Security Headers وHSTS خارج التطوير.