using FluentValidation;
using LmsPlatform.Application.DTOs.Courses;
using LmsPlatform.Domain.Enums;

namespace LmsPlatform.Application.Validators;

public class UpsertLessonRequestValidator : AbstractValidator<UpsertLessonRequest>
{
    public UpsertLessonRequestValidator()
    {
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
                .Must(IsHttpsUrl).WithMessage("الرابط يجب أن يكون https صحيحًا");
        });

        When(x => x.LessonType == LessonType.Text, () =>
        {
            RuleFor(x => x.TextContent).NotEmpty().WithMessage("محتوى الدرس مطلوب");
        });

        // Pdf: الملف يُرفع بعد إنشاء الدرس عبر POST /api/lessons/{id}/file
    }

    private static bool IsHttpsUrl(string? url)
        => Uri.TryCreate(url, UriKind.Absolute, out var u) && u.Scheme == Uri.UriSchemeHttps;
}