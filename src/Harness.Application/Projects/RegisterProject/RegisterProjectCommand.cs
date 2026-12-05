using Mediator;

namespace Harness.Application.Projects.RegisterProject;

public sealed record RegisterProjectCommand(string Repository, string Goal, string? LocalPath = null) : ICommand<ProjectSummary?>;
