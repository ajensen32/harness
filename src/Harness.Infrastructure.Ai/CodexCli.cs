using Harness.Application.Delivery;
using Harness.Application.Workspace;
using System.Diagnostics;
using System.Text.RegularExpressions;

namespace Harness.Infrastructure.Ai;

internal static class CodexCli
{
    internal static async Task<string?> RunAsync(string[] args, string? input, string? directory, CancellationToken ct)
    {
        var start = new ProcessStartInfo("codex")
        {
            WorkingDirectory = directory ?? Path.GetTempPath(),
            RedirectStandardInput = true, RedirectStandardOutput = true, RedirectStandardError = true,
            UseShellExecute = false, CreateNoWindow = true
        };
        foreach (var arg in args) start.ArgumentList.Add(arg);
        // A standalone child has no Windows packaged-app identity or parent app-server session.
        // Keep the user's CODEX_HOME and the requested read-only/workspace-write sandbox.
        foreach (var key in new[] { "OPENAI_API_KEY", "CODEX_API_KEY", "ConnectionStrings__Harness", "HARNESS_DB_PASSWORD",
            "CODEX_WINDOWS_REGISTERED_CORE", "CODEX_APP_RUNTIME_CLI_PATH", "CODEX_THREAD_ID", "CODEX_SESSION_ID",
            "CODEX_APP_TOOLS_PIPE_PATH", "CODEX_PERMISSION_PROFILE", "CODEX_TOOL_CALL_ID", "CODEX_CI" })
            start.Environment.Remove(key);
        try
        {
            using var process = Process.Start(start)!;
            using var stop = ct.Register(() => { if (!process.HasExited) process.Kill(true); });
            var output = process.StandardOutput.ReadToEndAsync(ct);
            var error = process.StandardError.ReadToEndAsync(ct);
            if (input != null) await process.StandardInput.WriteLineAsync(input.AsMemory(), ct);
            process.StandardInput.Close();
            await process.WaitForExitAsync(ct);
            var stdout = (await output).Trim();
            var stderr = (await error).Trim();
            if (process.ExitCode != 0) return null;
            return args[0] is "login" or "cloud" ? (stdout + "\n" + stderr).Trim() : stdout;
        }
        catch (System.ComponentModel.Win32Exception) { return null; }
    }

    public static async Task<bool> SignedInAsync(CancellationToken ct) =>
        (await RunAsync(["login", "status"], null, null, ct))?.Contains("Logged in using ChatGPT", StringComparison.Ordinal) == true;

    public static async Task<AgentResult> CloudAsync(AgentRequest request, Func<string, Task> checkpoint, CancellationToken ct)
    {
        // The experimental CLI writes diagnostics into its working folder. Keep them out of user checkouts.
        var temp = Directory.CreateTempSubdirectory("harness-cloud-");
        try
        {
            var id = request.ResumeId;
            if (id == null)
            {
                List<string> args = ["cloud", "exec", "--env", request.Environment!];
                if (!string.IsNullOrEmpty(request.Branch)) args.AddRange(["--branch", request.Branch]);
                args.Add(request.Prompt);
                var created = await RunAsync(args.ToArray(), null, temp.FullName, ct);
                id = Regex.Match(created ?? "", @"\btask_[a-zA-Z0-9_-]+\b").Value;
                if (id.Length == 0) throw new WorkspaceException("Cannot confirm Codex Cloud submission. Check the cloud task list before retrying.");
                await checkpoint(id);
                return new("Submitted to Codex Cloud.", true);
            }
            var status = await RunAsync(["cloud", "status", id], null, temp.FullName, ct);
            if (status == null) throw new WorkspaceException("Cloud status unavailable. Recheck this task before resubmitting.");
            if (Regex.IsMatch(status, @"\b(failed|cancelled|canceled|error)\b", RegexOptions.IgnoreCase))
                throw new WorkspaceException("Codex Cloud reported a failure. Inspect the remote task.");
            if (!Regex.IsMatch(status, @"\b(ready|completed|finished|success)\b", RegexOptions.IgnoreCase))
                return new("Codex Cloud is processing this task.", true);
            var diff = await RunAsync(["cloud", "diff", id], null, temp.FullName, ct);
            return new(string.IsNullOrWhiteSpace(diff) ? "Cloud task complete. Check the remote result." : diff[..Math.Min(diff.Length, 24000)]);
        }
        finally { temp.Delete(true); }
    }
}
