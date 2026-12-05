using Harness.Domain.Projects;
using Mediator;

namespace Harness.Application.Projects.RegisterProject;

public sealed class RegisterProjectCommandHandler(IProjectStore store)
    : ICommandHandler<RegisterProjectCommand, ProjectSummary?>
{
    public async ValueTask<ProjectSummary?> Handle(RegisterProjectCommand command, CancellationToken cancellationToken)
    {
        var project = Project.Register(command.Repository, command.Goal);
        return await store.TryAddAsync(project, cancellationToken) ? ProjectSummary.From(project) : null;
    }
}
