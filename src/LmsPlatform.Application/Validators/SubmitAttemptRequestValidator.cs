using FluentValidation;
using LmsPlatform.Application.DTOs.Quizzes;

namespace LmsPlatform.Application.Validators;

public class SubmitAttemptRequestValidator : AbstractValidator<SubmitAttemptRequest>
{
    public SubmitAttemptRequestValidator()
    {
        RuleFor(x => x.Answers).NotNull().WithMessage("الإجابات مطلوبة")
            .Must(a => a == null || a.Count <= 500).WithMessage("عدد الإجابات أكبر من المسموح");

        RuleForEach(x => x.Answers).ChildRules(a =>
        {
            a.RuleFor(i => i.QuestionId).GreaterThan(0).WithMessage("رقم السؤال غير صحيح");
            a.RuleFor(i => i.OptionIds).NotNull().WithMessage("الاختيارات مطلوبة")
                .Must(o => o == null || o.Count <= 10).WithMessage("عدد الاختيارات أكبر من المسموح");
        }).When(x => x.Answers != null);
    }
}