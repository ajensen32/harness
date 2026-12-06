using Harness.Application.Workspace;

namespace Harness.Infrastructure.Workspace;

public sealed class FolderPicker : IFolderPicker
{
    private readonly SemaphoreSlim gate = new(1, 1);

    // Constant script only. Neither paths nor user inputs are interpolated into a shell.
    private const string Script = """
        $ErrorActionPreference = 'Stop'
        [Console]::OutputEncoding = [Text.Encoding]::UTF8
        Add-Type -AssemblyName System.Windows.Forms
        [Windows.Forms.Application]::EnableVisualStyles()
        $folder = New-Object Windows.Forms.FolderBrowserDialog
        $folder.Description = 'Choose a project folder for Harness'
        try {
            if ($folder.ShowDialog() -eq 'OK') { [Console]::Write($folder.SelectedPath) }
        } finally { $folder.Dispose() }
        """;

    public async Task<string?> PickAsync(CancellationToken ct)
    {
        if (!OperatingSystem.IsWindows() || !Environment.UserInteractive)
            throw new WorkspaceException("Native browsing needs a Windows desktop. Enter a folder path instead.");
        if (!await gate.WaitAsync(0, ct)) throw new WorkspaceException("A folder picker is already open.");
        try
        {
            var exe = Path.Combine(Environment.SystemDirectory, "WindowsPowerShell", "v1.0", "powershell.exe");
            var path = await CommandLine.RunAsync(exe, ["-NoProfile", "-STA", "-Command", Script], ct, seconds: 180)
                ?? throw new WorkspaceException("Could not open the Windows picker. Enter a folder path instead.");
            return path.Length == 0 ? null : path;
        }
        finally { gate.Release(); }
    }
}
