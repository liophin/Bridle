using Bridle.Domain.Notes;
using FluentValidation;

namespace Bridle.Application.Features.Notes.Commands.UpdateNote;

public sealed class UpdateNoteCommandValidator : AbstractValidator<UpdateNoteCommand>
{
    public UpdateNoteCommandValidator()
    {
        RuleFor(command => command.Id).NotEmpty();
        RuleFor(command => command.Title).NotEmpty().MaximumLength(Note.TitleMaxLength);
        RuleFor(command => command.Content).MaximumLength(Note.ContentMaxLength);
    }
}
