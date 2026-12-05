using Mediator;

namespace Harness.Application.Projects.RegisterProject;

public sealed record RegisterProjectCommand(string Repository, string Goal) : ICommand<ProjectSummary?>;
