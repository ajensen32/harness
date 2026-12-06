using Mediator;

namespace Harness.Application.Agents.QueueImprover;

public sealed record QueueImproverCommand(Guid ProjectId, Guid RequestId) : ICommand<Guid>;
