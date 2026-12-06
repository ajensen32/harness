namespace Harness.Domain.Delivery;

public sealed record Proposal(string Title, string Scope, string Acceptance, int[] DependsOn,
    string? Repository = null, string[]? Files = null, string? Exclusions = null, string[]? RequirementIds = null,
    string? Approach = null, string? Risks = null, string? Rollback = null, string[]? Changes = null,
    Guid[]? Prerequisites = null, string? Contracts = null, string[]? Validation = null, string[]? FileActions = null);
