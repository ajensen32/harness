using System.Diagnostics;
using System.Text.Json;
using Harness.Application.Delivery;
using Harness.Application.Delivery.BrowserAction;
using Harness.Application.Workspace;

namespace Harness.Infrastructure.Workspace;

public sealed class BrowserHost(string clientRoot) : IBrowserHost, IDisposable
{
    private readonly SemaphoreSlim gate = new(1, 1);
    private Process? process;
    private (Guid Project, Guid Session) owner;

    public async Task<BrowserFrame> RunAsync(BrowserActionCommand c, CancellationToken ct)
    {
        using var deadline = CancellationTokenSource.CreateLinkedTokenSource(ct);
        deadline.CancelAfter(TimeSpan.FromSeconds(25));
        if (!await gate.WaitAsync(TimeSpan.FromSeconds(4), ct)) throw new WorkspaceException("Browser busy. Retry shortly.");
        try
        {
            if (process is { HasExited: true }) Close();
            if (process != null && owner != (c.ProjectId, c.Session))
                throw new WorkspaceException("Close the other preview first. Idle sessions expire in five minutes.");
            if (c.Action == "stop") { Close(); return new(); }
            if (c.Action == "start")
            {
                Close();
                var script = Path.Combine(clientRoot, "scripts", "browser.mjs");
                if (!File.Exists(script)) throw new WorkspaceException("Start Harness using the desktop launcher for browser checks.");
                process = Process.Start(new ProcessStartInfo("node")
                {
                    ArgumentList = { script }, WorkingDirectory = clientRoot, UseShellExecute = false,
                    RedirectStandardInput = true, RedirectStandardOutput = true, RedirectStandardError = true,
                    StandardInputEncoding = new System.Text.UTF8Encoding(false), StandardOutputEncoding = System.Text.Encoding.UTF8,
                    CreateNoWindow = true
                });
                process?.BeginErrorReadLine();
                owner = (c.ProjectId, c.Session);
            }
            if (process == null) throw new WorkspaceException("Start a new browser session.");
            var input = JsonSerializer.Serialize(new { c.Action, c.Target, c.Value, c.Mobile }, JsonSerializerOptions.Web);
            await process.StandardInput.WriteLineAsync(input.AsMemory(), deadline.Token);
            var line = await process.StandardOutput.ReadLineAsync(deadline.Token);
            if (line is not { Length: > 0 and < 7500000 }) throw new InvalidDataException();
            return JsonSerializer.Deserialize<BrowserFrame>(line, JsonSerializerOptions.Web) ?? throw new InvalidDataException();
        }
        catch (WorkspaceException) { throw; }
        catch (Exception)
        {
            Close();
            ct.ThrowIfCancellationRequested();
            throw new WorkspaceException("Browser session stopped. Check Node, Playwright and Edge or Chromium.");
        }
        finally { gate.Release(); }
    }

    public async Task SaveAsync(Guid projectId, Guid imageId, string png, CancellationToken ct)
    {
        if (!ChatFiles.Valid([new("preview.png", "image/png", png)]))
            throw new WorkspaceException("Preview exceeds the 5 MB screenshot limit.");
        var path = ScreenshotStore.Location(projectId, imageId);
        Directory.CreateDirectory(Path.GetDirectoryName(path)!);
        try { await File.WriteAllBytesAsync(path, Convert.FromBase64String(png), ct); }
        catch { File.Delete(path); throw; }
    }

    private void Close()
    {
        try { if (process is { HasExited: false }) process.Kill(true); }
        catch (InvalidOperationException) { }
        process?.Dispose();
        process = null;
    }

    public void Dispose() { Close(); gate.Dispose(); }
}
