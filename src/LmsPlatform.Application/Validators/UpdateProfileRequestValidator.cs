using FluentValidation;
using LmsPlatform.Application.Common;
using LmsPlatform.Application.DTOs.Profile;

namespace LmsPlatform.Application.Validators;

public class UpdateProfileRequestValidator : AbstractValidator<UpdateProfileRequest>
{
    public UpdateProfileRequestValidator()
    {
        RuleFor(x => x.FullName).NotEmpty().WithMessage("الاسم الكامل مطلوب")
            .Length(2, 150).WithMessage("الاسم من 2 إلى 150 حرفًا");

        RuleFor(x => x.Phone)
            .Matches(@"^\+?[0-9]+$").WithMessage("أرقام و + فقط")
            .Length(7, 20).WithMessage("الهاتف من 7 إلى 20 رقمًا")
            .When(x => !string.IsNullOrWhiteSpace(x.Phone));

        RuleFor(x => x.Email)
            .EmailAddress().WithMessage("صيغة الإيميل غير صحيحة")
            .MaximumLength(256).WithMessage("الإيميل طويل جدًا")
            .When(x => !string.IsNullOrWhiteSpace(x.Email));

        RuleFor(x => x.Email).Custom((email, ctx) =>
        {
            var fix = EmailTypos.Suggest(email);
            if (fix is not null)
                ctx.AddFailure($"الإيميل يبدو فيه خطأ إملائي، هل تقصد {fix}؟");
        });
    }
}