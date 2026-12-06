using Harness.Application.Projects.ListProjects;
using Harness.Application.Projects.RegisterProject;
using Mediator;

namespace Harness.Web;

internal static class ProjectEndpoints
{
    internal sealed record Registration(string Repository, string Goal, string? LocalPath = null, string? Name = null,
        string[]? Repositories = null, string? Account = null);

    public static void MapProjects(this IEndpointRouteBuilder routes)
    {
        var projects = routes.MapGroup("/api/projects");
        projects.MapGet("/", async (string? search, IMediator mediator, CancellationToken ct) =>
            Results.Ok(await mediator.Send(new ListProjectsQuery(search ?? ""), ct)));

        projects.MapPost("/", async (Registration request, IMediator mediator, CancellationToken ct) =>
        {
            var result = await mediator.Send(new RegisterProjectCommand(request.Repository, request.Goal, request.LocalPath, request.Name, request.Repositories, request.Account), ct);
            return result is null
                ? Results.Problem(statusCode: 409, title: "This repository is already registered.")
                : Results.Json(result, statusCode: 201);
        });
    }
}
