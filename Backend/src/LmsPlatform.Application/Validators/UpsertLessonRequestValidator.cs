using FluentValidation;
using LmsPlatform.Application.Common;
using LmsPlatform.Application.DTOs.Courses;
using LmsPlatform.Application.Options;
using LmsPlatform.Domain.Enums;
using Microsoft.Extensions.Options;

namespace LmsPlatform.Application.Validators;

public class UpsertLessonRequestValidator : AbstractValidator<UpsertLessonRequest>
{
    private readonly IReadOnlySet<VideoProvider> _allowed;

    public UpsertLessonRequestValidator(IOptions<VideoOptions> video)
    {
        _allowed = video.Value.ResolveProviders();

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
                .Must(IsAllowedVideoUrl).WithMessage("رابط الفيديو غير مدعوم، استخدم رابط يوتيوب أو Vimeo أو Google Drive");
        });

        When(x => x.LessonType == LessonType.Text, () =>
        {
            RuleFor(x => x.TextContent).NotEmpty().WithMessage("محتوى الدرس مطلوب");
        });

        // Pdf: الملف يُرفع بعد إنشاء الدرس عبر POST /api/lessons/{id}/file
    }

    private bool IsAllowedVideoUrl(string? url)
    {
        var parsed = VideoUrl.TryParse(url);
        return parsed is not null && _allowed.Contains(parsed.Provider);
    }
}