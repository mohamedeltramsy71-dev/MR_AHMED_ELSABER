using FluentValidation;
using LmsPlatform.Application.DTOs.StudentCourses;

namespace LmsPlatform.Application.Validators;

public class JoinCourseRequestValidator : AbstractValidator<JoinCourseRequest>
{
    public JoinCourseRequestValidator()
    {
        // الصيغة لا تُفحص هنا عمدًا: أي كود غلط يُحسب محاولة فاشلة في الخدمة
        RuleFor(x => x.AccessCode).NotEmpty().WithMessage("كود الدخول مطلوب")
            .MaximumLength(32).WithMessage("كود الدخول غير صحيح");
    }
}