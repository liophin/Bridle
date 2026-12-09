using Bridle.Application.Common.Validation;
using Bridle.Application.Features.Notes.Commands.CreateNote;
using Bridle.Application.Features.Notes.Commands.UpdateNote;
using Bridle.Domain.Common;
using Bridle.Domain.Notes;
using FluentValidation;

namespace Bridle.UnitTests.Notes;

public sealed class NoteTests
{
    [Fact]
    public void Create_trims_the_title_and_drops_blank_content()
    {
        var note = Note.Create("  Title  ", "   ", isPinned: true);

        note.Title.ShouldBe("Title");
        note.Content.ShouldBeNull();
        note.IsPinned.ShouldBeTrue();
        note.Id.ShouldNotBe(Guid.Empty);
    }

    [Fact]
    public void A_note_needs_a_title() =>
        Should.Throw<DomainException>(() => Note.Create(" ", null, isPinned: false));

    [Fact]
    public void The_title_has_a_maximum_length() =>
        Should.Throw<DomainException>(() => Note.Create(new string('x', Note.TitleMaxLength + 1), null, isPinned: false));

    [Fact]
    public void Update_replaces_every_field()
    {
        var note = Note.Create("Old", "Old body", isPinned: true);

        note.Update("New", null, isPinned: false);

        note.Title.ShouldBe("New");
        note.Content.ShouldBeNull();
        note.IsPinned.ShouldBeFalse();
    }

    [Fact]
    public void The_create_validator_reports_stable_codes()
    {
        var result = new CreateNoteCommandValidator().Validate(new CreateNoteCommand(string.Empty, new string('x', Note.ContentMaxLength + 1), false));

        result.Errors.Select(FieldError.From).Select(error => error.Code)
            .ShouldBe([ValidationCodes.Required, ValidationCodes.MaxLength], ignoreOrder: true);
    }

    [Fact]
    public void The_update_validator_requires_an_id()
    {
        var result = new UpdateNoteCommandValidator().Validate(new UpdateNoteCommand(Guid.Empty, "Title", null, false));

        result.Errors.ShouldHaveSingleItem().PropertyName.ShouldBe(nameof(UpdateNoteCommand.Id));
    }

    [Fact]
    public void A_valid_command_passes() =>
        new CreateNoteCommandValidator().Validate(new CreateNoteCommand("Title", "Body", true)).IsValid.ShouldBeTrue();
}
