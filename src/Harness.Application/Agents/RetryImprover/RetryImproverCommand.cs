using Mediator;

namespace Harness.Application.Agents.RetryImprover;

public sealed record RetryImproverCommand(Guid ProjectId, Guid RunId) : ICommand<Guid>;
