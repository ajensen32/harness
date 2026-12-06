using Mediator;

namespace Harness.Application.Projects.RegisterProject;

public sealed record RegisterProjectCommand(string Repository, string Goal, string? LocalPath = null, string? Name = null,
    string[]? Repositories = null, string? Account = null) : ICommand<ProjectSummary?>;
