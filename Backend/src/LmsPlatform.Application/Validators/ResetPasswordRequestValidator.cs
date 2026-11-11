using FluentValidation;
using LmsPlatform.Application.DTOs.Students;

namespace LmsPlatform.Application.Validators;

public class ResetPasswordRequestValidator : AbstractValidator<ResetPasswordRequest>
{
    public ResetPasswordRequestValidator()
    {
        RuleFor(x => x.NewPassword).NotEmpty().WithMessage("كلمة المرور مطلوبة")
            .MinimumLength(8).WithMessage("كلمة المرور 8 أحرف على الأقل")
            .MaximumLength(64).WithMessage("كلمة المرور 64 حرفًا كحد أقصى")
            .Matches("[A-Za-z]").WithMessage("يجب أن تحتوي على حرف")
            .Matches("[0-9]").WithMessage("يجب أن تحتوي على رقم");
    }
}