namespace Harness.Domain.Delivery;

public sealed record DecisionPolicy(bool Technical = true, bool Business = false, bool ExternalReads = true,
    bool ExternalWrites = false, string Database = "Off", string Delivery = "Plans", bool Security = false,
    int MaxTasks = 3, int MaxCalls = 12, DateTimeOffset? ExpiresAt = null)
{
    public void Validate()
    {
        if (Database is not ("Off" or "Read" or "Write" or "Schema" or "Destructive") ||
            Delivery is not ("Plans" or "Draft" or "Merge" or "Deploy") ||
            MaxTasks is < 1 or > 50 || MaxCalls is < 1 or > 100)
            throw new DeliveryConflict("Choose valid authority levels and limits.");
    }

    public bool AllowsFiles(IEnumerable<string> files)
    {
        foreach (var file in files)
        {
            var path = "/" + file.ToLowerInvariant();
            if (path.Contains("/.github/workflows/") || path.EndsWith("/.env") || path.EndsWith(".pem") ||
                path.EndsWith(".pfx") || path.EndsWith(".key")) return false;
            if ((path.Contains("/migrations/") || path.EndsWith(".sql")) && !Allows("schema")) return false;
            if ((path.Contains("/auth/") || path.Contains("/security/") || path.Contains("/identity/")) && !Allows("security")) return false;
        }
        return true;
    }

    public bool Current => ExpiresAt == null || ExpiresAt > DateTimeOffset.UtcNow;
    public bool Allows(string category) => Current && category switch
    {
        "technical" => Technical,
        "business" => Business,
        "externalRead" => ExternalReads,
        "externalWrite" => ExternalWrites,
        "security" => Security,
        "databaseRead" => Database != "Off",
        "databaseWrite" => Database is "Write" or "Schema" or "Destructive",
        "schema" => Database is "Schema" or "Destructive",
        "destructive" => Database == "Destructive",
        _ => false
    };
}
