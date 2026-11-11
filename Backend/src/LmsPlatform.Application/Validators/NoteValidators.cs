using FluentValidation;
using LmsPlatform.Application.Common;
using LmsPlatform.Application.DTOs.Notes;

namespace LmsPlatform.Application.Validators;

public class CreateNoteRequestValidator : AbstractValidator<CreateNoteRequest>
{
    public CreateNoteRequestValidator()
    {
        RuleFor(x => x.CourseId).GreaterThan(0).WithMessage("الكورس مطلوب");
        RuleFor(x => x.Message).MaximumLength(NoteRules.MaxTextLength).WithMessage("الملاحظة 1000 حرف كحد أقصى");
    }
}

public class DeliverNoteRequestValidator : AbstractValidator<DeliverNoteRequest>
{
    public DeliverNoteRequestValidator()
    {
        RuleFor(x => x.Reply).MaximumLength(NoteRules.MaxTextLength).WithMessage("الرد 1000 حرف كحد أقصى");
    }
}

public class RejectNoteRequestValidator : AbstractValidator<RejectNoteRequest>
{
    public RejectNoteRequestValidator()
    {
        RuleFor(x => x.Reply).MaximumLength(NoteRules.MaxTextLength).WithMessage("الرد 1000 حرف كحد أقصى");
    }
}