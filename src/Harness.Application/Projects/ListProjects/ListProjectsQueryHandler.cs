using Mediator;

namespace Harness.Application.Projects.ListProjects;

public sealed class ListProjectsQueryHandler(IProjectStore store)
    : IQueryHandler<ListProjectsQuery, IReadOnlyList<ProjectSummary>>
{
    public async ValueTask<IReadOnlyList<ProjectSummary>> Handle(ListProjectsQuery query, CancellationToken cancellationToken)
    {
        var projects = await store.ListAsync(query.Search.Trim().ToLowerInvariant(), cancellationToken);
        return projects.Select(ProjectSummary.From).ToArray();
    }
}
