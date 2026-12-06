using Harness.Application.Workspace;

namespace Harness.Infrastructure.Workspace;

public sealed class FolderPicker : IFolderPicker
{
    private readonly SemaphoreSlim gate = new(1, 1);

    public async Task<string?> PickAsync(CancellationToken ct)
    {
        if (!OperatingSystem.IsWindows() || !Environment.UserInteractive)
            throw new WorkspaceException("Native browsing needs a Windows desktop. Enter a folder path instead.");
        if (!await gate.WaitAsync(0, ct)) throw new WorkspaceException("A folder picker is already open.");
        try
        {
            using var deadline = CancellationTokenSource.CreateLinkedTokenSource(ct);
            deadline.CancelAfter(TimeSpan.FromMinutes(3));
            var result = new TaskCompletionSource<string?>(TaskCreationOptions.RunContinuationsAsynchronously);
            var token = deadline.Token;
            var thread = new Thread(() =>
            {
                try
                {
                    if (!OperatingSystem.IsWindows()) throw new PlatformNotSupportedException();
                    result.TrySetResult(WindowsFolderDialog.Show(token));
                }
                catch (Exception) { result.TrySetException(new WorkspaceException("Could not open Explorer. Enter a folder path instead.")); }
            }) { IsBackground = true, Name = "Choose project folder" };
            thread.SetApartmentState(ApartmentState.STA);
            thread.Start();
            return await result.Task.WaitAsync(token);
        }
        catch (OperationCanceledException) when (!ct.IsCancellationRequested)
        {
            throw new WorkspaceException("Folder selection timed out. Try again or enter a path.");
        }
        finally { gate.Release(); }
    }
}
