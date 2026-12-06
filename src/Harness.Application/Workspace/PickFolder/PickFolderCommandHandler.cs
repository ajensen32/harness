using Mediator;
using Harness.Application.Workspace;

namespace Harness.Application.Workspace.PickFolder;

public sealed class PickFolderCommandHandler(IFolderPicker picker) : ICommandHandler<PickFolderCommand, FolderSelection>
{
    public async ValueTask<FolderSelection> Handle(PickFolderCommand r, CancellationToken ct)
    {
        return new FolderSelection(await picker.PickAsync(ct));
    }
}
