using Harness.Domain.Agents;

namespace Harness.Application.Agents.Improver;

public sealed record ImproverSettings(bool Enabled, string Model);
public sealed record ImproverRequest(Guid Id, string Title, string Status, DateTimeOffset Created, DateTimeOffset? CompletedAt);
public sealed record ImproverProject(Guid Id, string Name, string? Account, bool Enabled, string Model, ImproverRequest[] Requests);
public sealed record ImproverRunView(Guid ProjectId, string ProjectName, string RequestTitle, ImproverRun Run);
public sealed record ImproverFindingView(Guid ProjectId, string ProjectName, string RequestTitle, string RunStatus,
    ImproverFinding Finding);
public sealed record ApplyImproverFix(Guid SourceProjectId, Guid FindingId, Guid TargetProjectId, string Account);
