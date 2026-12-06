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
        return await store.TryAddAsync(project, cancellationToken) ? ProjectSummary.From(project) : null;
    }
}
