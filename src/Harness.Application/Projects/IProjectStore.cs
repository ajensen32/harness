using Harness.Domain.Delivery;
using Harness.Domain.Projects;

namespace Harness.Application.Projects;

public interface IProjectStore
{
    /// <summary>Returns false only when this repository has already been registered.</summary>
    Task<bool> TryAddAsync(Project project, CancellationToken cancellationToken, DeliveryBoard? board = null);

    /// <summary>Returns matching projects, newest first.</summary>
    Task<IReadOnlyList<Project>> ListAsync(string search, CancellationToken cancellationToken);
}
