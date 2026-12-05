using Mediator;

namespace Harness.Application.Workspace.DiscoverRepositories;

public sealed record DiscoverRepositoriesQuery(string? Folder, bool GitHub) : IQuery<Discovery>;
