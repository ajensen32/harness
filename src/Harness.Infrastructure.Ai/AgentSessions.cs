#pragma warning disable MCPSDK001
using Harness.Application.Delivery;
using Harness.Application.Workspace;
using Microsoft.Copilot;

namespace Harness.Infrastructure.Ai;

public sealed class AgentSessions : IAgentSessions
{
    private static CopilotClient Client() => new(new CopilotClientOptions
    {
        Mode = CopilotClientMode.CodingAgent,
        GitHub = new() { UseLoggedInUser = true },
        Runtime = RuntimeConnection.ForSpawnedStdio()
    });

    public async Task<RuntimeInventory> InventoryAsync(string? directory, CancellationToken ct)
    {
        using var timeout = CancellationTokenSource.CreateLinkedTokenSource(ct);
        timeout.CancelAfter(TimeSpan.FromSeconds(30));
        var token = timeout.Token;
        var codex = await CodexCli.SignedInAsync(token);
        var authenticated = false;
        string? login = null;
        try
        {
            await using var client = Client();
            await client.StartAsync(token);
            var status = await client.GetAuthStatusAsync(token);
            authenticated = status.IsAuthenticated;
            login = status.Login;
        }
        catch (Exception ex) when (ex is not OperationCanceledException) { /* Missing runtime or sign-in. */ }
        return new(codex, authenticated, login, LocalExtensions.Skills(directory),
            await LocalExtensions.ServersAsync(token), LocalExtensions.Plugins(),
            Environment.GetEnvironmentVariable("DOTNET_RUNNING_IN_CONTAINER") != "true");
    }

    public async Task<AgentResult> RunAsync(AgentRequest request, Func<string, Task> checkpoint, CancellationToken ct)
    {
        using var timeout = CancellationTokenSource.CreateLinkedTokenSource(ct);
        timeout.CancelAfter(TimeSpan.FromMinutes(request.Write ? 30 : 5));
        var token = timeout.Token;
        try
        {
            if (request.Provider is "codex" or "codex-cloud")
            {
                if (!await CodexCli.SignedInAsync(token)) throw new WorkspaceException("Sign in to Codex with ChatGPT on this host.");
                return request.Provider == "codex-cloud"
                    ? await CodexCli.CloudAsync(request, checkpoint, token)
                    : await SubscriptionBridge.RunAsync(request, token);
            }
            if (request.Provider is not ("copilot" or "copilot-cloud")) throw new WorkspaceException("Unknown provider.");
            await using var client = Client();
            await client.StartAsync(token);
            var account = await client.GetAuthStatusAsync(token);
            if (!account.IsAuthenticated) throw new WorkspaceException("Sign in to GitHub Copilot on this host.");
            var cloud = request.Provider == "copilot-cloud";
            var repo = request.Repository.Split('/');
            var options = new CreateSessionOptions
            {
                Cloud = cloud ? new CloudSessionOptions { Repository = new CloudSessionRepository
                    { Owner = repo[0], Name = repo[1], Branch = request.Branch } } : null,
                WorkingDirectory = cloud ? null : request.Directory ?? Path.GetTempPath(),
                Skills = cloud ? new() : new() { Directories = LocalExtensions.SkillDirectories(request.Directory)
                    .Where(d => !d.Contains(".codex")).ToList() },
                Permissions = new() { OnRequest = (permission, _) => Task.FromResult(
                    Allowed(permission, request) ? Microsoft.Copilot.Rpc.PermissionDecision.ApproveOnce() : Microsoft.Copilot.Rpc.PermissionDecision.UserNotAvailable()) }
            };
            await using var session = await client.CreateSessionAsync(options, token);
            if (cloud) await checkpoint(session.SessionId);
            var message = await session.SendAndWaitAsync(request.Prompt, TimeSpan.FromMinutes(28), token);
            return new(message?.Data.Content ?? throw new WorkspaceException("No response was returned by Copilot."));
        }
        catch (OperationCanceledException) when (!ct.IsCancellationRequested)
        {
            throw new WorkspaceException("The agent timed out. Check its session before retrying.");
        }
        catch (Exception ex) when (ex is not (WorkspaceException or OperationCanceledException))
        {
            throw new WorkspaceException("The agent could not complete the request. Verify sign-in, model availability and organization policy.");
        }
    }

    private static bool Allowed(PermissionRequest permission, AgentRequest request)
    {
        if (permission.ManagedApprovalRequired is true || request.Directory == null) return false;
        string? path = permission switch
        {
            PermissionRequestRead read => read.ResolvedPath,
            PermissionRequestWrite write when request.Write => write.ResolvedPath,
            _ => null
        };
        if (path == null || !Path.IsPathFullyQualified(path)) return false;
        var relative = Path.GetRelativePath(request.Directory, path);
        return !Path.IsPathRooted(relative) && !relative.StartsWith("..") &&
               !relative.Split(Path.DirectorySeparatorChar).Contains(".git", StringComparer.OrdinalIgnoreCase);
    }
}
