using System.Diagnostics;
using Harness.Application.Delivery;
using Harness.Application.Workspace;

namespace Harness.Infrastructure.Ai;

public sealed class CopilotLogin : ICopilotLogin
{
    private readonly SemaphoreSlim gate = new(1);
    public async Task<bool> ConnectAsync(CancellationToken ct)
    {
        if (!OperatingSystem.IsWindows() || Environment.GetEnvironmentVariable("DOTNET_RUNNING_IN_CONTAINER") == "true")
            throw new WorkspaceException("Use copilot login on the desktop, then refresh.");
        if (!await gate.WaitAsync(0, ct)) throw new WorkspaceException("A sign-in is already in progress.");
        try
        {
            var local = Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData);
            var paths = new[] { Path.Combine(local,"Harness","tools","node_modules","@github","copilot-win32-x64","copilot.exe"),
                Path.Combine(local,"Microsoft","WinGet","Links","copilot.exe") };
            var exe = paths.FirstOrDefault(File.Exists) ??
                throw new WorkspaceException("Install GitHub Copilot CLI or run copilot login in your terminal, then refresh.");
            var start = new ProcessStartInfo(exe, "login --web-flow")
            {
                CreateNoWindow = true, UseShellExecute = false, WorkingDirectory = local,
                RedirectStandardError = true, RedirectStandardOutput = true
            };
            foreach (var key in start.Environment.Keys.Where(k => k.StartsWith("ConnectionStrings__", StringComparison.OrdinalIgnoreCase)
                || k is "HARNESS_DB_PASSWORD" or "GITHUB_TOKEN" or "GH_TOKEN" or "COPILOT_GITHUB_TOKEN").ToArray())
                start.Environment.Remove(key);
            using var process = Process.Start(start) ?? throw new WorkspaceException("Copilot CLI could not start.");
            using var timeout = CancellationTokenSource.CreateLinkedTokenSource(ct);
            timeout.CancelAfter(TimeSpan.FromMinutes(5));
            try
            {
                await process.WaitForExitAsync(timeout.Token);
                if (process.ExitCode != 0) throw new WorkspaceException("Sign-in did not finish. Retry or use copilot login.");
                return true;
            }
            catch (OperationCanceledException)
            {
                if (!process.HasExited) process.Kill(true);
                if (ct.IsCancellationRequested) throw;
                throw new WorkspaceException("Sign-in expired. Try again.");
            }
        }
        finally { gate.Release(); }
    }
}
