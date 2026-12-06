using System.Text.RegularExpressions;

namespace Harness.Domain.Projects;

public sealed class Project
{
    public const int GoalLimit = 1000;

    private Project() { } // EF materializes persisted values.

    public string Name { get; private init; } = "";
    public string? LocalPath { get; private init; }
    public bool LocalOnly { get; private init; }
    public Guid Id { get; private init; }
    public string Repository { get; private init; } = "";
    public string Goal { get; private init; } = "";
    public DateTimeOffset CreatedAt { get; private init; }

    public static bool IsRepository(string? value) =>
        value?.Trim() is { Length: <= 140 } slug &&
        Regex.IsMatch(slug, @"\A[a-zA-Z0-9](?:[a-zA-Z0-9-]{0,37}[a-zA-Z0-9])?/(?!\.{1,2}\z)[a-zA-Z0-9._-]{1,100}\z");

    public static Project Register(string repository, string goal, string? localPath = null, bool localOnly = false, string? name = null)
    {
        if (!IsRepository(repository))
            throw new ArgumentException("Use owner/repository.", nameof(repository));
        ArgumentException.ThrowIfNullOrWhiteSpace(goal);
        if (goal.Trim().Length > GoalLimit)
            throw new ArgumentOutOfRangeException(nameof(goal));

        return new Project
        {
            Name = (name ?? "").Trim(),
            Id = Guid.NewGuid(),
            LocalPath = localPath,
            LocalOnly = localOnly,
            Repository = repository.Trim().ToLowerInvariant(),
            Goal = goal.Trim(),
            CreatedAt = DateTimeOffset.UtcNow
        };
    }
}
