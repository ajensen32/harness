namespace Harness.Application.Delivery;

public sealed record ModelChoice(string Id, string Name, bool Vision, string[] Efforts, double? Rate);
public sealed record RuntimeInventory(bool Copilot, string? Login, string[] Skills, string[] Servers,
    string[] Plugins, bool Native, ModelChoice[] Models, string[] Tools, string? Notice = null);
public sealed record ChatFile(string Name, string Mime, string Data);
public sealed record AgentRequest(string Model, string Prompt, string? Directory = null,
    Guid ProjectId = default, string? Account = null, ChatFile[]? Files = null,
    string? Effort = null, bool Discovery = false, bool Structured = false, ChatTurn? Turn = null);
public interface IAgentSessions
{
    Task<RuntimeInventory> InventoryAsync(string? directory, CancellationToken ct);
    Task<string> RunAsync(AgentRequest request, CancellationToken ct);
}
