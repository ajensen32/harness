namespace Harness.Application.Delivery;

public sealed record RuntimeInventory(bool Codex, bool Copilot, string? Login, string[] Skills,
    string[] Servers, string[] Plugins, bool Native);
public sealed record AgentRequest(string Provider, string Prompt, string Repository, string? Directory = null,
    bool Write = false, string? Branch = null, string? Environment = null, string? ResumeId = null, Guid ProjectId = default);
public sealed record AgentResult(string Text, bool Pending = false);

public interface IAgentSessions
{
    Task<RuntimeInventory> InventoryAsync(string? directory, CancellationToken ct);
    Task<AgentResult> RunAsync(AgentRequest request, Func<string, Task> checkpoint, CancellationToken ct);
}
