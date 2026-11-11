using System.Text.Json.Serialization;
using LmsPlatform.API.Extensions;
using LmsPlatform.API.Filters;
using LmsPlatform.API.Hubs;
using LmsPlatform.API.Middleware;
using LmsPlatform.API.Services;
using LmsPlatform.Application;
using LmsPlatform.Application.Interfaces;
using LmsPlatform.Infrastructure;
using LmsPlatform.Infrastructure.Persistence;
using Microsoft.AspNetCore.Http.Features;
using Microsoft.AspNetCore.HttpOverrides;
using Microsoft.AspNetCore.SignalR;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.FileProviders;
using Serilog;
using Serilog.Events;

var builder = WebApplication.CreateBuilder(args);

// السجلات: ملفات يومية في App_Data/logs (30 يومًا). مستوى Microsoft = Warning مقصود:
// سجل الطلبات في ASP.NET Core يكتب الـ query string كاملًا وفيه access_token الخاص بالـ SignalR
builder.Host.UseSerilog((ctx, cfg) => cfg
    .MinimumLevel.Information()
    .MinimumLevel.Override("Microsoft", LogEventLevel.Warning)
    .MinimumLevel.Override("Microsoft.Hosting.Lifetime", LogEventLevel.Information)
    .MinimumLevel.Override("System", LogEventLevel.Warning)
    .Enrich.FromLogContext()
    .WriteTo.Console()
    .WriteTo.File(
        Path.Combine(ctx.HostingEnvironment.ContentRootPath, "App_Data", "logs", "log-.txt"),
        rollingInterval: RollingInterval.Day,
        retainedFileCountLimit: 30,
        shared: true));

builder.Services.AddApplication();
builder.Services.AddInfrastructure(builder.Configuration);
builder.Services.AddMemoryCache();
builder.Services.AddHttpContextAccessor();
builder.Services.AddScoped<ICurrentUser, CurrentUser>();
builder.Services.AddJwtAuth(builder.Configuration);
builder.Services.AddAppRateLimiting(builder.Configuration);

// ورا Reverse Proxy: الـ IP والبروتوكول الحقيقيان (لا يُوثَق إلا في الـ Proxies المعروفة، الافتراضي Loopback)
builder.Services.Configure<ForwardedHeadersOptions>(o =>
    o.ForwardedHeaders = ForwardedHeaders.XForwardedFor | ForwardedHeaders.XForwardedProto);

// الوقت الفعلي: Hub واحد للشات والإشعارات، والـ Enums تُرسل نصوصًا، وحدود الإرسال بفلتر.
// تفاصيل أخطاء الـ Hub تظهر في Development فقط
builder.Services.AddSingleton<HubRateLimiter>();
builder.Services.AddSignalR(o =>
{
    o.AddFilter<HubRateLimitFilter>();
    o.EnableDetailedErrors = builder.Environment.IsDevelopment();
})
    .AddJsonProtocol(o => o.PayloadSerializerOptions.Converters.Add(new JsonStringEnumConverter()));
builder.Services.AddSingleton<IUserIdProvider, UserIdProvider>();
builder.Services.AddSingleton<IPresenceTracker, PresenceTracker>();
builder.Services.AddSingleton<IRealtimeNotifier, SignalRRealtimeNotifier>();

// حدود رفع الملفات (30 MB) وكل نوع ملف له حده الخاص داخل LocalFileStorage
builder.Services.Configure<FormOptions>(o => o.MultipartBodyLengthLimit = 30 * 1024 * 1024);
builder.WebHost.ConfigureKestrel(o =>
{
    o.AddServerHeader = false;
    o.Limits.MaxRequestBodySize = 30 * 1024 * 1024;
});

builder.Services.AddControllers(o => o.Filters.Add<ValidationFilter>())
    .AddJsonOptions(o => o.JsonSerializerOptions.Converters.Add(new JsonStringEnumConverter()));

builder.Services.AddEndpointsApiExplorer();
builder.Services.AddSwaggerWithJwt();

var app = builder.Build();

// في غير Development: لا إقلاع بإعدادات تطوير أو Placeholders (الرسائل لا تحتوي قيم الأسرار)
if (!app.Environment.IsDevelopment())
{
    var check = StartupChecks.Validate(app.Configuration);

    foreach (var warning in check.Warnings)
        app.Logger.LogWarning("Configuration warning: {Warning}", warning);

    if (check.Errors.Count > 0)
        throw new InvalidOperationException("Invalid production configuration:" + Environment.NewLine
            + "- " + string.Join(Environment.NewLine + "- ", check.Errors));
}

app.UseForwardedHeaders();

// تسجيل الطلبات (المسار فقط بدون query string) و/health لا يُسجَّل
app.UseSerilogRequestLogging(o => o.GetLevel = (http, _, ex) =>
    ex is not null || http.Response.StatusCode >= 500 ? LogEventLevel.Error
    : http.Request.Path.StartsWithSegments("/health") ? LogEventLevel.Verbose
    : LogEventLevel.Information);

app.UseMiddleware<ExceptionHandlingMiddleware>();

if (app.Environment.IsDevelopment())
{
    app.UseSwagger();
    app.UseSwaggerUI();
}
else
{
    app.UseHsts();
}

app.UseHttpsRedirection();
app.UseMiddleware<SecurityHeadersMiddleware>();

// ملفات الـ Angular (wwwroot) والرفع: كاش حسب نوع الملف
app.UseStaticFiles(new StaticFileOptions
{
    OnPrepareResponse = ctx =>
        ctx.Context.Response.Headers["Cache-Control"] = StaticCachePolicy.CacheControlFor(ctx.Context.Request.Path)
});

// أدوات التطوير (صفحة اختبار الـ Hub) تُخدم في Development فقط
if (app.Environment.IsDevelopment())
{
    var devTools = Path.Combine(app.Environment.ContentRootPath, "DevTools");
    if (Directory.Exists(devTools))
    {
        app.UseStaticFiles(new StaticFileOptions
        {
            FileProvider = new PhysicalFileProvider(devTools),
            RequestPath = "/dev"
        });
    }
}

app.UseAuthentication();
app.UseRateLimiter();
app.UseAuthorization();
app.UseMiddleware<MustChangePasswordMiddleware>();
app.MapControllers();
app.MapHub<AppHub>("/hubs/app");

// آخر أولوية: مسارات الـ Angular ترجع index.html، وأي شيء آخر 404
app.MapFallback(SpaFallback.HandleAsync);

using (var scope = app.Services.CreateScope())
{
    var db = scope.ServiceProvider.GetRequiredService<AppDbContext>();
    await db.Database.MigrateAsync();
    await scope.ServiceProvider.GetRequiredService<DbSeeder>().SeedAsync(app.Environment.ContentRootPath);
}

app.Run();