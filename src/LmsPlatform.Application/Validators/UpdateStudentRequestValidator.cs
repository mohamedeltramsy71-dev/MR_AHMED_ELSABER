using FluentValidation;
using LmsPlatform.Application.Common;
using LmsPlatform.Application.DTOs.Students;

namespace LmsPlatform.Application.Validators;

public class UpdateStudentRequestValidator : AbstractValidator<UpdateStudentRequest>
{
    public UpdateStudentRequestValidator()
    {
        RuleFor(x => x.FullName).NotEmpty().WithMessage("الاسم الكامل مطلوب")
            .Length(2, 150).WithMessage("الاسم من 2 إلى 150 حرفًا");

        RuleFor(x => x.Email).NotEmpty().WithMessage("الإيميل مطلوب")
            .EmailAddress().WithMessage("صيغة الإيميل غير صحيحة")
            .MaximumLength(256).WithMessage("الإيميل طويل جدًا");

        RuleFor(x => x.Email).Custom((email, ctx) =>
        {
            var fix = EmailTypos.Suggest(email);
            if (fix is not null)
                ctx.AddFailure($"الإيميل يبدو فيه خطأ إملائي، هل تقصد {fix}؟");
        });

        RuleFor(x => x.Phone)
            .Matches(@"^\+?[0-9]+$").WithMessage("أرقام و + فقط")
            .Length(7, 20).WithMessage("الهاتف من 7 إلى 20 رقمًا")
            .When(x => !string.IsNullOrWhiteSpace(x.Phone));
    }
}