using System.Text;
using System.Text.Json;
using Harness.Application.Delivery;
using Harness.Application.Workspace;
using Harness.Domain.Delivery;

namespace Harness.Infrastructure.Workspace;

public sealed class ScreenshotStore(string clientRoot) : IScreenshotStore
{
    private readonly SemaphoreSlim gate = new(1, 1);
    internal static string Location(Guid project, Guid id) => Path.Combine(
        Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),
        "Harness", "screenshots", project.ToString("N"), id.ToString("N") + ".png");

    public async Task CaptureAsync(Guid project, Screenshot image, StaticPreview? preview, CancellationToken ct)
    {
        var script = Path.Combine(clientRoot, "scripts", "capture.mjs");
        if (!File.Exists(script)) throw new WorkspaceException("Use the desktop launcher to enable browser screenshots.");
        if (!await gate.WaitAsync(0, ct)) throw new WorkspaceException("A capture is in progress. Try again shortly.");
        try
        {
            var html = preview == null ? null : await ReadHtml(preview, ct);
            if (html == null && !PreviewUrl.Allowed(image.Source)) throw new WorkspaceException("Choose a local preview.");
            var input = JsonSerializer.Serialize(new { html, url = html == null ? image.Source : null, mobile = image.Mobile });
            var output = await CommandLine.RunAsync("node", [script], ct, input, clientRoot, 40);
            if (output is not { Length: > 0 and <= 7000000 })
                throw new WorkspaceException("Could not capture the page. Check the local address and install Edge or Playwright Chromium.");
            var png = Convert.FromBase64String(output);
            if (!ChatFiles.Valid([new("preview.png", "image/png", output)]))
                throw new WorkspaceException("The image was invalid or exceeded 5 MB.");
            var path = Location(project, image.Id);
            Directory.CreateDirectory(Path.GetDirectoryName(path)!);
            try { await File.WriteAllBytesAsync(path, png, ct); }
            catch { Discard(project, image.Id); throw; }
        }
        finally { gate.Release(); }
    }

    private static async Task<string> ReadHtml(StaticPreview preview, CancellationToken ct)
    {
        using var client = await GitHubAccess.ConnectAsync(ct);
        var login = (await GitHubAccess.GetAsync(client, "user", ct)).GetProperty("login").GetString();
        if (!string.Equals(login, preview.Account, StringComparison.OrdinalIgnoreCase))
            throw new WorkspaceException("Switch to the project's GitHub identity first.");
        var file = string.Join("/", preview.Path.Split('/').Select(Uri.EscapeDataString));
        var data = await GitHubAccess.GetAsync(client, $"repos/{preview.Repository}/contents/{file}?ref={preview.Head}", ct);
        if (data.GetProperty("type").GetString() != "file" || data.GetProperty("size").GetInt32() is < 1 or > 512000 ||
            data.GetProperty("encoding").GetString() != "base64" || data.GetProperty("path").GetString() != preview.Path)
            throw new WorkspaceException("Choose one standalone HTML file under 500 KiB.");
        return Encoding.UTF8.GetString(Convert.FromBase64String(data.GetProperty("content").GetString()!));
    }

    public async Task<byte[]> ReadAsync(Guid project, Guid image, CancellationToken ct)
    {
        var path = Location(project, image);
        if (!File.Exists(path)) throw new WorkspaceException("Screenshot unavailable on this computer.");
        return await File.ReadAllBytesAsync(path, ct);
    }

    public void Discard(Guid project, Guid image) => File.Delete(Location(project, image));
}
