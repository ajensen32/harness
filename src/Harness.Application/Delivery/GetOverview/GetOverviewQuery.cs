using Mediator;
using Harness.Domain.Delivery;
using Harness.Application.Workspace;

namespace Harness.Application.Delivery.GetOverview;

public sealed record GetOverviewQuery(bool IncludeCompleted = true) : IQuery<IReadOnlyList<ProjectOverview>>;
