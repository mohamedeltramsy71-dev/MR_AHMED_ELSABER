using FluentValidation;
using LmsPlatform.Application.DTOs.Courses;
using LmsPlatform.Application.Options;
using LmsPlatform.Domain.Enums;
using Microsoft.Extensions.Options;

namespace LmsPlatform.Application.Validators;

public class UpsertLessonRequestValidator : AbstractValidator<UpsertLessonRequest>
{
    private readonly string[] _allowedHosts;

    public UpsertLessonRequestValidator(IOptions<VideoOptions> video)
    {
        _allowedHosts = video.Value.AllowedHosts is { Length: > 0 }
            ? video.Value.AllowedHosts
            : VideoOptions.DefaultHosts;

        RuleFor(x => x.Title).NotEmpty().WithMessage("عنوان الدرس مطلوب")
            .MaximumLength(200).WithMessage("العنوان 200 حرف كحد أقصى");

        RuleFor(x => x.LessonType).IsInEnum().WithMessage("نوع الدرس غير صحيح");

        RuleFor(x => x.DurationSeconds).GreaterThan(0).WithMessage("المدة يجب أن تكون أكبر من صفر")
            .When(x => x.DurationSeconds.HasValue);

        When(x => x.LessonType == LessonType.Video, () =>
        {
            RuleFor(x => x.ContentUrl).Cascade(CascadeMode.Stop)
                .NotEmpty().WithMessage("رابط الفيديو مطلوب")
                .MaximumLength(500).WithMessage("الرابط طويل جدًا")
                .Must(IsAllowedVideoUrl).WithMessage("رابط الفيديو غير مسموح، استخدم رابط التضمين من Bunny Stream");
        });

        When(x => x.LessonType == LessonType.Text, () =>
        {
            RuleFor(x => x.TextContent).NotEmpty().WithMessage("محتوى الدرس مطلوب");
        });

        // Pdf: الملف يُرفع بعد إنشاء الدرس عبر POST /api/lessons/{id}/file
    }

    // https فقط، والمضيف يطابق القائمة المعتمدة تمامًا (يمنع خدعة مثل host.evil.com)
    private bool IsAllowedVideoUrl(string? url)
    {
        if (!Uri.TryCreate(url, UriKind.Absolute, out var u) || u.Scheme != Uri.UriSchemeHttps)
            return false;

        return _allowedHosts.Contains(u.Host, StringComparer.OrdinalIgnoreCase);
    }
}