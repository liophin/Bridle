using Bridle.Domain.Notes;
using FluentValidation;

namespace Bridle.Application.Features.Notes.Commands.CreateNote;

public sealed class CreateNoteCommandValidator : AbstractValidator<CreateNoteCommand>
{
    public CreateNoteCommandValidator()
    {
        RuleFor(command => command.Title).NotEmpty().MaximumLength(Note.TitleMaxLength);
        RuleFor(command => command.Content).MaximumLength(Note.ContentMaxLength);
    }
}
