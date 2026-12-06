using System.Diagnostics;
using Harness.Application.Workspace;

namespace Harness.Infrastructure.Workspace;

internal static class CommandLine
{
    public static async Task<string?> RunAsync(string binary, IEnumerable<string> args,
        CancellationToken ct, string? input = null, string? cwd = null, int seconds = 10)
    {
        var start = new ProcessStartInfo(binary)
        {
            WorkingDirectory = cwd ?? Path.GetTempPath(), UseShellExecute = false,
            RedirectStandardOutput = true, RedirectStandardError = true,
            RedirectStandardInput = true, CreateNoWindow = true
        };
        foreach (var arg in args) start.ArgumentList.Add(arg);
        start.Environment["GCM_INTERACTIVE"] = "never";
        start.Environment["GIT_TERMINAL_PROMPT"] = "0";
        start.Environment["GH_PROMPT_DISABLED"] = "1";
        foreach (var key in start.Environment.Keys.Where(k => k.StartsWith("ConnectionStrings__", StringComparison.OrdinalIgnoreCase)
            || k is "HARNESS_DB_PASSWORD" or "HARNESS_TEST_DB").ToArray())
            start.Environment.Remove(key);
        if (binary == "node")
            foreach (var key in new[] { "GITHUB_TOKEN", "GH_TOKEN", "COPILOT_GITHUB_TOKEN", "NODE_OPTIONS" })
                start.Environment.Remove(key);
        using var timeout = CancellationTokenSource.CreateLinkedTokenSource(ct);
        timeout.CancelAfter(TimeSpan.FromSeconds(seconds));
        try
        {
            using var process = Process.Start(start)!;
            using var stop = timeout.Token.Register(() => { if (!process.HasExited) process.Kill(true); });
            var output = process.StandardOutput.ReadToEndAsync(timeout.Token);
            var errors = process.StandardError.ReadToEndAsync(timeout.Token);
            if (input != null) await process.StandardInput.WriteAsync(input.AsMemory(), timeout.Token);
            process.StandardInput.Close();
            await process.WaitForExitAsync(timeout.Token);
            await errors;
            return process.ExitCode == 0 ? (await output).Trim() : null;
        }
        catch (System.ComponentModel.Win32Exception) { return null; }
        catch (OperationCanceledException) when (!ct.IsCancellationRequested)
        {
            throw new WorkspaceException("The local command timed out. Check the repository and try again.");
        }
    }
}
