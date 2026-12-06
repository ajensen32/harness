using FluentValidation;
using Mediator;
using Harness.Application.Workspace;

namespace Harness.Application.Workspace.PickFolder;

public sealed class PickFolderValidator : AbstractValidator<PickFolderCommand>
{
    public PickFolderValidator()
    {
        RuleFor(x => x.Interactive).Equal(true);
    }
}
