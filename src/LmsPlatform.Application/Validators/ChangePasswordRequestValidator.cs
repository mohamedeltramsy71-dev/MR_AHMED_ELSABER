using FluentValidation;
using LmsPlatform.Application.DTOs.Auth;

namespace LmsPlatform.Application.Validators;

public class ChangePasswordRequestValidator : AbstractValidator<ChangePasswordRequest>
{
    public ChangePasswordRequestValidator()
    {
        RuleFor(x => x.CurrentPassword).NotEmpty().WithMessage("كلمة المرور الحالية مطلوبة");

        RuleFor(x => x.NewPassword)
            .NotEmpty().WithMessage("كلمة المرور الجديدة مطلوبة")
            .MinimumLength(8).WithMessage("كلمة المرور 8 أحرف على الأقل")
            .MaximumLength(64).WithMessage("كلمة المرور 64 حرفًا كحد أقصى")
            .Matches("[A-Za-z]").WithMessage("يجب أن تحتوي على حرف")
            .Matches("[0-9]").WithMessage("يجب أن تحتوي على رقم")
            .NotEqual(x => x.CurrentPassword).WithMessage("كلمة المرور الجديدة يجب أن تختلف عن الحالية");
    }
}