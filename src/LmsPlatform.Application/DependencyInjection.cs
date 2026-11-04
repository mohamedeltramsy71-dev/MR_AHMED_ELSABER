using FluentValidation;
using LmsPlatform.Application.Interfaces;
using LmsPlatform.Application.Services;
using LmsPlatform.Application.Validators;
using Microsoft.Extensions.DependencyInjection;

namespace LmsPlatform.Application;

public static class DependencyInjection
{
    public static IServiceCollection AddApplication(this IServiceCollection services)
    {
        services.AddValidatorsFromAssemblyContaining<LoginRequestValidator>();

        services.AddScoped<IAuthService, AuthService>();
        services.AddScoped<ILevelService, LevelService>();
        services.AddScoped<IStudentService, StudentService>();
        services.AddScoped<ICourseAccessService, CourseAccessService>();
        services.AddScoped<ICourseService, CourseService>();
        services.AddScoped<ICourseMediaService, CourseMediaService>();
        services.AddScoped<ISectionService, SectionService>();
        services.AddScoped<ILessonService, LessonService>();
        services.AddScoped<IEnrollmentService, EnrollmentService>();
        services.AddScoped<ICertificateService, CertificateService>();
        services.AddScoped<ICertificateDownloadService, CertificateDownloadService>();
        services.AddScoped<IProgressService, ProgressService>();
        services.AddScoped<ILearningService, LearningService>();
        services.AddScoped<IQuizService, QuizService>();
        services.AddScoped<IQuizAttemptService, QuizAttemptService>();
        services.AddScoped<IReviewService, ReviewService>();
        services.AddScoped<INotificationService, NotificationService>();
        services.AddScoped<IChatService, ChatService>();
        services.AddScoped<INoteService, NoteService>();

        return services;
    }
}