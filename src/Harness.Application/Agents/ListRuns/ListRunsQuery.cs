using Harness.Application.Agents.Improver;
using Mediator;

namespace Harness.Application.Agents.ListRuns;

public sealed record ListRunsQuery : IQuery<IReadOnlyList<ImproverRunView>>;
