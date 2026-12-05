using Mediator;
using Harness.Domain.Delivery;
using Harness.Application.Workspace;

namespace Harness.Application.Delivery.RunNext;

public sealed record RunNextCommand(Guid ProjectId, bool Reconcile, bool Poll) : ICommand<bool>;
