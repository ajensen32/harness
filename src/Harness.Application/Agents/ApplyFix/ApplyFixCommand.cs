using Harness.Application.Agents.Improver;
using Mediator;

namespace Harness.Application.Agents.ApplyFix;

public sealed record ApplyFixCommand(ApplyImproverFix Request) : ICommand<ApplyFixResult>;
public sealed record ApplyFixResult(Guid RequestId, Guid ProjectId);
