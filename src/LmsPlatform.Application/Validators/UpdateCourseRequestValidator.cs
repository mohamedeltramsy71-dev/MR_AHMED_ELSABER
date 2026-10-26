using FluentValidation;
using LmsPlatform.Application.DTOs.Courses;

namespace LmsPlatform.Application.Validators;

public class UpdateCourseRequestValidator : AbstractValidator<UpdateCourseRequest>
{
    public UpdateCourseRequestValidator()
    {
        RuleFor(x => x.Title).NotEmpty().WithMessage("عنوان الكورس مطلوب")
            .Length(3, 200).WithMessage("العنوان من 3 إلى 200 حرف");
        RuleFor(x => x.LevelId).GreaterThan(0).WithMessage("المستوى مطلوب");
        RuleFor(x => x.ShortDescription).MaximumLength(500).WithMessage("الوصف المختصر 500 حرف كحد أقصى");
    }
}