using Mediator;

namespace Harness.Application.Agents.DismissFinding;

public sealed record DismissFindingCommand(Guid ProjectId, Guid FindingId) : ICommand<bool>;
