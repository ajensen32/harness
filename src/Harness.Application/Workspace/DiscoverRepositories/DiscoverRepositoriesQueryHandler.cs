using Mediator;

namespace Harness.Application.Workspace.DiscoverRepositories;

public sealed class DiscoverRepositoriesQueryHandler(ILocalWorkspace workspace) : IQueryHandler<DiscoverRepositoriesQuery, Discovery>
{
    public async ValueTask<Discovery> Handle(DiscoverRepositoriesQuery request, CancellationToken ct)
    {
        return await workspace.DiscoverAsync(request.Folder, request.GitHub, ct);
    }
}
