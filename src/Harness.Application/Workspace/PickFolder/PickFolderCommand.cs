using Mediator;
using Harness.Application.Workspace;

namespace Harness.Application.Workspace.PickFolder;

public sealed record PickFolderCommand(bool Interactive) : ICommand<FolderSelection>;
