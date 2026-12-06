using Harness.Application.Agents.Improver;
using Mediator;

namespace Harness.Application.Agents.ListFindings;

public sealed record ListFindingsQuery : IQuery<IReadOnlyList<ImproverFindingView>>;
