using Harness.Application.Delivery.QueueIntegration;
using Harness.Application.Delivery.StopTurn;
using Harness.Application.Delivery.AmendPlan;
using Harness.Application.Delivery.ClarifyQuestion;
using Harness.Application.Delivery.RetryRequest;
using Harness.Application.Delivery.InspectTools;
using Harness.Application.Delivery.GetToolPreferences;
using Harness.Application.Delivery.SaveToolPreferences;
using Harness.Application.Delivery.TestAgentTool;
using Harness.Application.Delivery.GetScreenshot;
using Harness.Application.Delivery.CaptureScreenshot;
using Harness.Application.Delivery.RecordAttention;
using Harness.Application.Delivery.SignIn;
using Harness.Application.Delivery.GetOverview;
using Harness.Application.Delivery.ConfigureProject;
using Harness.Application.Delivery.AnswerPermission;
using Harness.Application.Delivery.ListPermissions;
using Harness.Application.Delivery.InspectTask;
using Harness.Application.Delivery.InspectRuntime;
using Harness.Application.Delivery.SteerChat;
using Harness.Application.Delivery.GetBoard;
using Harness.Application.Delivery.RecordDecision;
using Harness.Application.Delivery.CreatePlan;
using Harness.Application.Delivery.ApproveTask;
using Harness.Application.Delivery.ReviewTask;
using Harness.Application.Delivery.DismissImprovement;
using Mediator;

namespace Harness.Web;

internal static class DeliveryEndpoints
{
    public static void MapDelivery(this IEndpointRouteBuilder routes)
    {
        var group = routes.MapGroup("/api/delivery");
        group.MapGet("/overview", (IMediator m, CancellationToken ct) => m.Send(new GetOverviewQuery(), ct));
        group.MapGet("/{id:guid}", (Guid id, IMediator m, CancellationToken ct) => m.Send(new GetBoardQuery(id), ct));
        group.MapGet("/permissions/{id:guid}", (Guid id, IMediator m, HttpResponse response, CancellationToken ct) =>
        {
            response.Headers.CacheControl = "no-store";
            return m.Send(new ListPermissionsQuery(id), ct);
        });
        group.MapPost("/permissions", (AnswerPermissionCommand message, IMediator m, CancellationToken ct) => m.Send(message, ct));
        group.MapPost("/signin", (SignInCommand message, IMediator m, CancellationToken ct) => m.Send(message, ct));
        group.MapGet("/runtime", (Guid? projectId, IMediator m, CancellationToken ct) => m.Send(new InspectRuntimeQuery(projectId), ct));
        group.MapPost("/browser", (Harness.Application.Delivery.BrowserAction.BrowserActionCommand message, HttpContext http, IMediator m, CancellationToken ct) =>
        {
            http.Response.Headers.CacheControl = "no-store";
            if (message.Action is "start" or "navigate" && Uri.TryCreate(message.Target, UriKind.Absolute, out var url)
                && (url.Port == http.Connection.LocalPort || url.Port == http.Request.Host.Port))
                throw new Harness.Domain.Delivery.DeliveryConflict("Choose the local application, not Harness.");
            return m.Send(message, ct);
        });
        group.MapPost("/screenshots", (CaptureScreenshotCommand message, IMediator m, CancellationToken ct) => m.Send(message, ct));
        group.MapGet("/screenshots/{projectId:guid}/{imageId:guid}", async (Guid projectId, Guid imageId, IMediator mediator,
            HttpResponse response, CancellationToken ct) =>
        {
            response.Headers.CacheControl = "private, no-store";
            response.Headers.XContentTypeOptions = "nosniff";
            return Results.File(await mediator.Send(new GetScreenshotQuery(projectId, imageId), ct), "image/png");
        });
        group.MapGet("/tools", (Guid projectId, string account, IMediator m, CancellationToken ct) => m.Send(new InspectToolsQuery(projectId, account), ct));
        group.MapGet("/tools/preferences", (Guid projectId, string account, IMediator m, CancellationToken ct) => m.Send(new GetToolPreferencesQuery(projectId, account), ct));
        group.MapPost("/tools/preferences", (SaveToolPreferencesCommand message, IMediator m, CancellationToken ct) => m.Send(message, ct));
        group.MapPost("/tools/test", async (TestAgentToolCommand message, IMediator m, CancellationToken ct) => Results.Json(await m.Send(message, ct)));
        group.MapPost("/amend", (AmendPlanCommand message, IMediator m, CancellationToken ct) => m.Send(message, ct));
        group.MapPost("/clarify", (ClarifyQuestionCommand message, IMediator m, CancellationToken ct) => m.Send(message, ct));
        group.MapPost("/retry", (RetryRequestCommand message, IMediator m, CancellationToken ct) => m.Send(message, ct));
        group.MapPost("/chat", ChatStream.Send);
        group.MapPost("/stop", (StopTurnCommand message, IMediator m, CancellationToken ct) => m.Send(message, ct));
        group.MapPost("/steer", (SteerChatCommand message, IMediator m, CancellationToken ct) => m.Send(message, ct));
        group.MapPost("/context", (ConfigureProjectCommand message, IMediator m, CancellationToken ct) => m.Send(message, ct));
        group.MapPost("/decisions", (RecordDecisionCommand message, IMediator m, CancellationToken ct) => m.Send(message, ct));
        group.MapPost("/plans", (CreatePlanCommand message, IMediator m, CancellationToken ct) => m.Send(message, ct));
        group.MapPost("/approve", (ApproveTaskCommand message, IMediator m, CancellationToken ct) => m.Send(message, ct));
        group.MapPost("/integrate", (QueueIntegrationCommand message, IMediator m, CancellationToken ct) => m.Send(message, ct));
        group.MapPost("/inspect", (InspectTaskCommand message, IMediator m, CancellationToken ct) => m.Send(message, ct));
        group.MapPost("/attention", (RecordAttentionCommand message, IMediator m, CancellationToken ct) => m.Send(message, ct));
        group.MapPost("/review", (ReviewTaskCommand message, IMediator m, CancellationToken ct) => m.Send(message, ct));
        group.MapPost("/dismiss", (DismissImprovementCommand message, IMediator m, CancellationToken ct) => m.Send(message, ct));
    }
}
