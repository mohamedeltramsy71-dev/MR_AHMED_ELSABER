using FluentValidation;
using LmsPlatform.Application.DTOs.Quizzes;

namespace LmsPlatform.Application.Validators;

public class UpsertQuizRequestValidator : AbstractValidator<UpsertQuizRequest>
{
    public UpsertQuizRequestValidator()
    {
        RuleFor(x => x.Title).NotEmpty().WithMessage("عنوان الاختبار مطلوب")
            .MaximumLength(200).WithMessage("العنوان 200 حرف كحد أقصى");

        RuleFor(x => x.Description).MaximumLength(1000).WithMessage("الوصف 1000 حرف كحد أقصى");

        RuleFor(x => x.PassingPercent).InclusiveBetween(1, 100).WithMessage("نسبة النجاح من 1 إلى 100");

        RuleFor(x => x.TimeLimitMinutes).GreaterThan(0).WithMessage("الوقت يجب أن يكون أكبر من صفر")
            .When(x => x.TimeLimitMinutes.HasValue);

        RuleFor(x => x.MaxAttempts).GreaterThan(0).WithMessage("عدد المحاولات يجب أن يكون أكبر من صفر")
            .When(x => x.MaxAttempts.HasValue);

        RuleFor(x => x.SectionId).GreaterThan(0).WithMessage("القسم غير صحيح")
            .When(x => x.SectionId.HasValue);
    }
}