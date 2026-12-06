using Harness.Domain.Delivery;
using Harness.Application.Workspace;
using System.Security.Cryptography;
using System.Text;
using Harness.Domain.Projects;
using Mediator;

namespace Harness.Application.Projects.RegisterProject;

public sealed class RegisterProjectCommandHandler(IProjectStore store, ILocalWorkspace workspace)
    : ICommandHandler<RegisterProjectCommand, ProjectSummary?>
{
    public async ValueTask<ProjectSummary?> Handle(RegisterProjectCommand command, CancellationToken cancellationToken)
    {
        var source = string.IsNullOrWhiteSpace(command.LocalPath) ? null :
            await workspace.InspectAsync(command.LocalPath, cancellationToken);
        var slug = command.Repository;
        if (source != null)
        {
            var hash = Convert.ToHexString(SHA256.HashData(Encoding.UTF8.GetBytes(source.Path)))[..12];
            slug = source.Repository ?? $"local/{hash}";
        }
        var idea = source == null && string.IsNullOrWhiteSpace(slug);
        if (idea) slug = $"idea/{Guid.NewGuid():N}";
        var project = Project.Register(slug, command.Goal, source?.Path, idea || source != null && source.Repository == null, command.Name);
        var links = (command.Repositories ?? []).Select(s => s.Trim().ToLowerInvariant())
            .Where(s => s != project.Repository).Select(s => new RepositoryLink(s, "Service", "")).ToArray();
        DeliveryBoard? board = null;
        if (links.Length > 0 || !string.IsNullOrWhiteSpace(command.Account))
        {
            board = new();
            var title = project.Name.Length > 0 ? project.Name : source?.Name ?? project.Repository;
            board.Configure(new(title[..Math.Min(title.Length, 100)], command.Account?.Trim() ?? "", "", links));
        }
        return await store.TryAddAsync(project, cancellationToken, board) ? ProjectSummary.From(project) : null;
    }
}
