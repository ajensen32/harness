namespace Harness.Domain.Delivery;

public sealed record Proposal(string Title, string Scope, string Acceptance, int[] DependsOn,
    string? Repository = null, string[]? Files = null, string? Exclusions = null);
