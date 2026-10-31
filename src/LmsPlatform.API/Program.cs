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
using Microsoft.AspNetCore.SignalR;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.FileProviders;

var builder = WebApplication.CreateBuilder(args);

builder.Services.AddApplication();
builder.Services.AddInfrastructure(builder.Configuration);
builder.Services.AddMemoryCache();
builder.Services.AddHttpContextAccessor();
builder.Services.AddScoped<ICurrentUser, CurrentUser>();
builder.Services.AddJwtAuth(builder.Configuration);

// الوقت الفعلي: Hub واحد للشات والإشعارات، والـ Enums تُرسل نصوصًا
builder.Services.AddSignalR()
    .AddJsonProtocol(o => o.PayloadSerializerOptions.Converters.Add(new JsonStringEnumConverter()));
builder.Services.AddSingleton<IUserIdProvider, UserIdProvider>();
builder.Services.AddSingleton<IPresenceTracker, PresenceTracker>();
builder.Services.AddSingleton<IRealtimeNotifier, SignalRRealtimeNotifier>();

// حدود رفع الملفات (30 MB) وكل نوع ملف له حده الخاص داخل LocalFileStorage
builder.Services.Configure<FormOptions>(o => o.MultipartBodyLengthLimit = 30 * 1024 * 1024);
builder.WebHost.ConfigureKestrel(o => o.Limits.MaxRequestBodySize = 30 * 1024 * 1024);

builder.Services.AddControllers(o => o.Filters.Add<ValidationFilter>())
    .AddJsonOptions(o => o.JsonSerializerOptions.Converters.Add(new JsonStringEnumConverter()));

builder.Services.AddEndpointsApiExplorer();
builder.Services.AddSwaggerWithJwt();

var app = builder.Build();

app.UseMiddleware<ExceptionHandlingMiddleware>();

if (app.Environment.IsDevelopment())
{
    app.UseSwagger();
    app.UseSwaggerUI();
}

app.UseHttpsRedirection();
app.UseStaticFiles();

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
app.UseAuthorization();
app.MapControllers();
app.MapHub<AppHub>("/hubs/app");

using (var scope = app.Services.CreateScope())
{
    var db = scope.ServiceProvider.GetRequiredService<AppDbContext>();
    await db.Database.MigrateAsync();
    await scope.ServiceProvider.GetRequiredService<DbSeeder>().SeedAsync(app.Environment.ContentRootPath);
}

app.Run();