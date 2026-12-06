using System.Text.Json;
using FluentValidation;
using Harness.Application.Delivery;
using Harness.Application.Delivery.DiscussProject;
using Harness.Application.Workspace;
using Harness.Domain.Delivery;
using Mediator;

namespace Harness.Web;

internal static class ChatStream
{
    private const string Format = "application/x-ndjson";

    public static async Task Send(DiscussProjectCommand message, IMediator mediator, ActiveTurns turns,
        HttpContext http, CancellationToken ct)
    {
        var response = http.Response;
        response.Headers.CacheControl = "no-store";
        if (!http.Request.Headers.Accept.Contains(Format))
        {
            await response.WriteAsJsonAsync(await mediator.Send(message, ct), ct);
            return;
        }

        var turn = turns.Start(message.ProjectId);
        response.ContentType = Format;
        async Task Emit(object frame)
        {
            await response.WriteAsync(JsonSerializer.Serialize(frame, JsonSerializerOptions.Web) + "\n", ct);
            await response.Body.FlushAsync(ct);
        }

        // A tab refresh drops the response stream. Only Stop, host shutdown or timeout cancels an Auto turn.
        var lifetime = http.RequestServices.GetRequiredService<IHostApplicationLifetime>();
        using var abort = CancellationTokenSource.CreateLinkedTokenSource(
            message.Mode == "Auto" ? lifetime.ApplicationStopping : ct, turn.StopToken);
        abort.CancelAfter(TimeSpan.FromMinutes(5));
        async Task<WorkspaceState> Execute()
        {
            try { return await mediator.Send(message with { Turn = turn }, abort.Token); }
            finally { turn.Complete(); }
        }

        var run = Execute();
        try
        {
            await Emit(new { kind = "start", turnId = turn.Id });
            await foreach (var step in turn.Updates.ReadAllAsync(ct)) await Emit(step);
            var result = await run;
            await Emit(new { kind = "done", state = result, truncated = turn.Truncated });
        }
        catch (Exception e) when (!ct.IsCancellationRequested)
        {
            var error = e switch
            {
                WorkspaceException or DeliveryConflict => e.Message,
                ValidationException invalid => string.Join(" ", invalid.Errors.Select(x => x.ErrorMessage)),
                _ => "This turn could not finish. Refresh before retrying."
            };
            await Emit(new { kind = "error", text = error });
        }
        finally
        {
            if (message.Mode != "Auto") await abort.CancelAsync();
            await ((Task)run).ConfigureAwait(ConfigureAwaitOptions.SuppressThrowing);
            turns.Finish(message.ProjectId, turn);
        }
    }
}
