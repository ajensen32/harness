namespace Harness.Application.Workspace;

public sealed record FolderSelection(string? Path);

public interface IFolderPicker
{
    Task<string?> PickAsync(CancellationToken ct);
}
