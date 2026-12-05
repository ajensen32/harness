using Harness.Domain.Projects;

namespace Harness.Application.Projects;

public sealed record ProjectSummary(Guid Id, string Repository, string Goal, DateTimeOffset CreatedAt, string? LocalPath, bool LocalOnly)
{
    internal static ProjectSummary From(Project project) =>
        new(project.Id, project.Repository, project.Goal, project.CreatedAt, project.LocalPath, project.LocalOnly);
}
