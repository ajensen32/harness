using Harness.Application.Agents.Improver;
using Mediator;

namespace Harness.Application.Agents.ListImproverProjects;

public sealed record ListImproverProjectsQuery : IQuery<IReadOnlyList<ImproverProject>>;
