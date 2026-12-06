namespace Harness.Application.Delivery;

public sealed record ModelChoice(string Id, string Name, bool Vision, string[] Efforts, double? Rate);
public sealed record RuntimeInventory(bool Copilot, string? Login, string[] Skills, string[] Servers,
    string[] Plugins, bool Native, ModelChoice[] Models, string[] Tools, string? Notice = null);
public sealed record ChatFile(string Name, string Mime, string Data);
public sealed record AgentTool(string Id, string Name, string Group, string Source, string Status,
    bool Authenticated, bool Eligible, bool Enabled, string? Reason = null);
public sealed record AgentToolCatalog(string? Account, AgentTool[] Tools, string? Notice = null);
public sealed record AgentToolPreferences(string[] EnabledTools, bool AutoAllowEligibleReads = true);
public interface IAgentTools
{
    Task<AgentToolCatalog> DiscoverAsync(string? directory, string? account, CancellationToken ct);
    Task<string> TestAsync(string toolId, string? directory, string? account, bool externalReads, bool databaseReads, CancellationToken ct);
}
public interface IAgentToolPreferences
{
    Task<AgentToolPreferences?> GetAsync(Guid projectId, string account, CancellationToken ct);
    Task SaveAsync(Guid projectId, string account, AgentToolPreferences preferences, CancellationToken ct);
}
public sealed record AgentRequest(string Model, string Prompt, string? Directory = null,
    Guid ProjectId = default, string? Account = null, ChatFile[]? Files = null,
    string? Effort = null, bool Discovery = false, bool Structured = false, ChatTurn? Turn = null,
    bool ExternalReads = true, bool DatabaseReads = false, string? ResponseSchema = null, string? ReadSources = null);
public interface IAgentSessions
{
    Task<RuntimeInventory> InventoryAsync(string? directory, CancellationToken ct);
    Task<string> RunAsync(AgentRequest request, CancellationToken ct);
}
