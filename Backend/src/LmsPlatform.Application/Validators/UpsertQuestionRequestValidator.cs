using FluentValidation;
using LmsPlatform.Application.DTOs.Quizzes;
using LmsPlatform.Domain.Enums;

namespace LmsPlatform.Application.Validators;

public class UpsertQuestionRequestValidator : AbstractValidator<UpsertQuestionRequest>
{
    private const int MaxOptions = 10;

    public UpsertQuestionRequestValidator()
    {
        RuleFor(x => x.Text).NotEmpty().WithMessage("نص السؤال مطلوب")
            .MaximumLength(2000).WithMessage("نص السؤال 2000 حرف كحد أقصى");

        RuleFor(x => x.QuestionType).IsInEnum().WithMessage("نوع السؤال غير صحيح");

        RuleFor(x => x.Points).GreaterThan(0).WithMessage("الدرجة يجب أن تكون أكبر من صفر")
            .LessThanOrEqualTo(100).WithMessage("الدرجة 100 كحد أقصى");

        RuleFor(x => x.Explanation).MaximumLength(1000).WithMessage("الشرح 1000 حرف كحد أقصى");

        RuleFor(x => x.ImageUrl)
            .MaximumLength(500).WithMessage("الرابط طويل جدًا")
            .Must(IsValidImageRef).WithMessage("رابط الصورة يجب أن يكون https أو مسار /uploads")
            .When(x => !string.IsNullOrWhiteSpace(x.ImageUrl));

        RuleFor(x => x.Options).NotNull().WithMessage("الاختيارات مطلوبة");

        RuleForEach(x => x.Options).ChildRules(o =>
        {
            o.RuleFor(p => p.Text).NotEmpty().WithMessage("نص الاختيار مطلوب")
                .MaximumLength(1000).WithMessage("نص الاختيار 1000 حرف كحد أقصى");
        }).When(x => x.Options != null);

        RuleFor(x => x.Options).Custom((options, ctx) =>
        {
            if (options is null) return;

            var count = options.Count;
            var correct = options.Count(o => o.IsCorrect);

            var error = ctx.InstanceToValidate.QuestionType switch
            {
                QuestionType.SingleChoice =>
                    count < 2 ? "السؤال يحتاج اختيارين على الأقل"
                    : correct != 1 ? "يجب تحديد إجابة صحيحة واحدة بالضبط" : null,

                QuestionType.MultipleChoice =>
                    count < 3 ? "السؤال متعدد الإجابات يحتاج 3 اختيارات على الأقل"
                    : correct < 1 ? "يجب تحديد إجابة صحيحة واحدة على الأقل" : null,

                QuestionType.TrueFalse =>
                    count != 2 ? "سؤال صح/خطأ يحتاج اختيارين بالضبط"
                    : correct != 1 ? "يجب تحديد إجابة صحيحة واحدة" : null,

                _ => null
            };

            if (error is null && count > MaxOptions)
                error = $"الحد الأقصى {MaxOptions} اختيارات";

            if (error is not null) ctx.AddFailure("options", error);
        });
    }

    private static bool IsValidImageRef(string? url)
    {
        if (string.IsNullOrWhiteSpace(url)) return true;

        if (url.StartsWith("/uploads/", StringComparison.OrdinalIgnoreCase)) return true;

        return Uri.TryCreate(url, UriKind.Absolute, out var u) && u.Scheme == Uri.UriSchemeHttps;
    }
}