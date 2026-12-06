using Mediator;

namespace Harness.Application.Agents.CancelImprover;

public sealed record CancelImproverCommand(Guid ProjectId, Guid RunId) : ICommand<bool>;
