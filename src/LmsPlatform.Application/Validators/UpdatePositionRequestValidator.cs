using FluentValidation;
using LmsPlatform.Application.DTOs.StudentCourses;

namespace LmsPlatform.Application.Validators;

public class UpdatePositionRequestValidator : AbstractValidator<UpdatePositionRequest>
{
    public UpdatePositionRequestValidator()
    {
        RuleFor(x => x.Seconds).InclusiveBetween(0, 86400).WithMessage("الموضع غير صحيح");
    }
}