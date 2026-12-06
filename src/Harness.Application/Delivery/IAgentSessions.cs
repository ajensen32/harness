namespace Harness.Application.Delivery;

public sealed record SkillCard(string Name, string Description, string Source, string? Content, bool Enabled, string? Path);
public sealed record ModelChoice(string Id, string Name, bool Vision, string[] Efforts, double? Rate, string? Vendor = null, string? Restriction = null);
public sealed record RuntimeInventory(bool Copilot, string? Login, string[] Skills, string[] Servers,
    string[] Plugins, bool Native, ModelChoice[] Models, string[] Tools, string? Notice = null, SkillCard[]? SkillCards = null, ModelChoice[]? Catalog = null);
public sealed record ChatFile(string Name, string Mime, string Data);
public sealed record AgentTool(string Id, string Name, string Group, string Source, string Status,
    bool Authenticated, bool Eligible, bool Enabled, string? Reason = null, string? Description = null, string? Parameters = null, string? Endpoint = null, string? Transport = null);
public sealed record ManagedServer(string Name, string Url);
public sealed record CheckedTool(string Name, string? Description, bool ReadOnly);
public sealed record ConnectionCheck(string Status, string Authentication, CheckedTool[] Tools, string? Detail = null);
public sealed record AgentToolCatalog(string? Account, AgentTool[] Tools, string? Notice = null, Dictionary<string, DateTimeOffset>? Usage = null);
public sealed record AgentToolPreferences(string[] EnabledTools, bool AutoAllowEligibleReads = true,
    ManagedServer[]? Servers = null, bool Inherited = false, string? PreferredModel = null, string? ReviewModel = null);
public interface IAgentTools
{
    Task<AgentToolCatalog> DiscoverAsync(string? directory, string? account, CancellationToken ct);
    Task<ConnectionCheck> TestAsync(string toolId, string? directory, string? account, bool externalReads,
        bool databaseReads, CancellationToken ct, ManagedServer[]? servers = null, bool login = false);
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
