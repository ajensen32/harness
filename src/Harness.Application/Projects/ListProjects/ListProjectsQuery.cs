using Mediator;

namespace Harness.Application.Projects.ListProjects;

public sealed record ListProjectsQuery(string Search = "") : IQuery<IReadOnlyList<ProjectSummary>>;
