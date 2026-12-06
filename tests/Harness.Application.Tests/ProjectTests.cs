using Harness.Application.Projects;
using Harness.Application.Projects.ListProjects;
using Harness.Application.Projects.RegisterProject;
using Harness.Domain.Projects;

namespace Harness.Application.Tests;

public class ProjectTests
{
    [Fact]
    public async Task DuplicateRegistrationDoesNotReportSuccess()
    {
        var handler = new RegisterProjectCommandHandler(new Store(), null!);
        Assert.Null(await handler.Handle(new("acme/test", "Goal"), default));
    }

    [Fact]
    public async Task QueryNormalizesInputAndPassesCancellation()
    {
        using var cancellation = new CancellationTokenSource();
        var store = new Store();
        var handler = new ListProjectsQueryHandler(store);
        await handler.Handle(new(" ACME "), cancellation.Token);
        Assert.Equal(("acme", cancellation.Token), store.Received);
    }

    private sealed class Store : IProjectStore
    {
        public (string, CancellationToken) Received { get; private set; }
        public Task<bool> TryAddAsync(Project project, CancellationToken token, Harness.Domain.Delivery.DeliveryBoard? board = null) => Task.FromResult(false);
        public Task<IReadOnlyList<Project>> ListAsync(string search, CancellationToken token)
        {
            Received = (search, token);
            return Task.FromResult<IReadOnlyList<Project>>([]);
        }
    }
}
