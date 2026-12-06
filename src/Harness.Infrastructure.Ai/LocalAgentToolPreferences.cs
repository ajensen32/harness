using System.Security.Cryptography;
using System.Text;
using System.Text.Json;
using Harness.Application.Delivery;

namespace Harness.Infrastructure.Ai;

/// <summary>Stores per-project, per-Copilot-account tool switches in this Windows user's local profile.</summary>
public sealed class LocalAgentToolPreferences : IAgentToolPreferences
{
    private static readonly SemaphoreSlim Gate = new(1, 1);
    private static readonly JsonSerializerOptions Json = new(JsonSerializerDefaults.Web);

    private static string FilePath(Guid projectId, string account)
    {
        var root = Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData);
        var key = Convert.ToHexString(SHA256.HashData(Encoding.UTF8.GetBytes(account.Trim().ToLowerInvariant())));
        return Path.Combine(root, "Harness", "tool-preferences", projectId.ToString("N"), key + ".json");
    }

    public async Task<AgentToolPreferences?> GetAsync(Guid projectId, string account, CancellationToken ct)
    {
        if (projectId == Guid.Empty || string.IsNullOrWhiteSpace(account)) return null;
        var path = FilePath(projectId, account);
        await Gate.WaitAsync(ct);
        try
        {
            if (!File.Exists(path)) return null;
            await using var input = File.OpenRead(path);
            return await JsonSerializer.DeserializeAsync<AgentToolPreferences>(input, Json, ct);
        }
        catch (JsonException) { return null; }
        finally { Gate.Release(); }
    }

    public async Task SaveAsync(Guid projectId, string account, AgentToolPreferences preferences, CancellationToken ct)
    {
        if (projectId == Guid.Empty || string.IsNullOrWhiteSpace(account))
            throw new ArgumentException("A project and account are required.");
        var path = FilePath(projectId, account);
        await Gate.WaitAsync(ct);
        try
        {
            Directory.CreateDirectory(Path.GetDirectoryName(path)!);
            var temporary = path + "." + Guid.NewGuid().ToString("N") + ".tmp";
            try
            {
                await using (var output = new FileStream(temporary, FileMode.CreateNew, FileAccess.Write, FileShare.None,
                    4096, FileOptions.Asynchronous | FileOptions.WriteThrough))
                    await JsonSerializer.SerializeAsync(output, preferences, Json, ct);
                File.Move(temporary, path, true);
            }
            finally { if (File.Exists(temporary)) File.Delete(temporary); }
        }
        finally { Gate.Release(); }
    }
}
