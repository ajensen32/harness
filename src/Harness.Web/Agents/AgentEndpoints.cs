using Harness.Application.Agents.Improver;
using Harness.Application.Agents.ApplyFix;
using Harness.Application.Agents.CancelImprover;
using Harness.Application.Agents.ConfigureImprover;
using Harness.Application.Agents.DismissFinding;
using Harness.Application.Agents.ListFindings;
using Harness.Application.Agents.ListImproverProjects;
using Harness.Application.Agents.ListRuns;
using Harness.Application.Agents.QueueImprover;
using Harness.Application.Agents.RetryImprover;
using Harness.Application.Agents.WatchReviews;
using Mediator;

namespace Harness.Web;

internal static class AgentEndpoints
{
    public static void MapAgents(this IEndpointRouteBuilder routes)
    {
        var group = routes.MapGroup("/api/agents");
        group.MapGet("/projects", (IMediator m, CancellationToken ct) => m.Send(new ListImproverProjectsQuery(), ct));
        group.MapGet("/activity", async (IMediator m, CancellationToken ct) =>
            TypedResults.ServerSentEvents(await m.Send(new WatchReviewsQuery(), ct)));
        group.MapGet("/runs", (IMediator m, CancellationToken ct) => m.Send(new ListRunsQuery(), ct));
        group.MapGet("/inbox", (IMediator m, CancellationToken ct) => m.Send(new ListFindingsQuery(), ct));
        group.MapPost("/settings", (ConfigureImproverCommand request, IMediator m, CancellationToken ct) => m.Send(request, ct));
        group.MapPost("/runs", async (QueueImproverCommand request, IMediator m, CancellationToken ct) =>
            Results.Ok(new { runId = await m.Send(request, ct) }));
        group.MapPost("/runs/retry", async (RetryImproverCommand request, IMediator m, CancellationToken ct) =>
            Results.Ok(new { runId = await m.Send(request, ct) }));
        group.MapPost("/runs/cancel", (CancelImproverCommand request, IMediator m, CancellationToken ct) => m.Send(request, ct));
        group.MapPost("/findings/dismiss", (DismissFindingCommand request, IMediator m, CancellationToken ct) => m.Send(request, ct));
        group.MapPost("/findings/apply", (ApplyFixCommand request, IMediator m, CancellationToken ct) => m.Send(request, ct));
    }
}
