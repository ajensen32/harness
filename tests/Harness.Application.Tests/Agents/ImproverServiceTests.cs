using Harness.Application.Agents.Improver;
using Harness.Application.Delivery;
using Harness.Application.Projects;
using Harness.Domain.Delivery;
using Harness.Domain.Projects;
using System.Text.Json;

namespace Harness.Application.Tests.Agents;

public sealed class ImproverServiceTests
{
    [Fact]
    public async Task Terminal_scan_is_opt_in_and_deduplicated_by_completion()
    {
        var fixture = new Fixture();
        var opted = fixture.Add("opted-in", true);
        var legacy = fixture.Add("legacy", false);
        var newRequest = new WorkRequest { Text = "new terminal request", Summary = "New completed request", Model = "claude-haiku-4.5", Account = "test-user", Status = "Completed", CompletedAt = DateTimeOffset.UtcNow.AddSeconds(1) };
        opted.Board.Requests.Add(newRequest);
        var service = fixture.Create();

        await service.ScanTerminalAsync(default);
        await service.ScanTerminalAsync(default);

        Assert.Single(opted.Board.ImproverRuns);
        Assert.Equal(newRequest.Id, opted.Board.ImproverRuns[0].SourceRequestId);
        Assert.Equal("Queued", opted.Board.ImproverRuns[0].Status);
        Assert.Empty(legacy.Board.ImproverRuns);
        Assert.Equal("Completed", opted.Board.Requests[0].Status);
    }

    [Fact]
    public async Task Process_persists_redacted_inputs_and_a_clean_result_without_changing_delivery()
    {
        var fixture = new Fixture();
        var state = fixture.Add("project", true, "password=do-not-store");
        var originalResult = state.Board.Requests[0].Status;
        var service = fixture.Create();
        await service.QueueManualAsync(state.Project.Id, state.Board.Requests[0].Id, default);
        string? runAtRequest = null;
        fixture.Agent.OnRun = (request, _) =>
        {
            fixture.Agent.LastRequest = request;
            runAtRequest = fixture.Read(state.Project.Id).Board.ImproverRuns.Single().Status;
            var id = state.Board.ImproverRuns.Single().Timeline.Single().Id;
            request.Turn!.Report("phase", "Waiting for Copilot");
            request.Turn.Report("delta", "raw secret response");
            return Task.FromResult(JsonSerializer.Serialize(new {
                assessment = new { @checked = "Intake", rationale = "Answer matched the question", limitations = "One event only", evidenceIds = new[] { id } },
                report = (object?)null, findings = Array.Empty<object>()
            }));
        };

        Assert.True(await service.ProcessOneAsync(default));

        var run = fixture.Read(state.Project.Id).Board.ImproverRuns.Single();
        Assert.NotNull(fixture.Agent.LastRequest);
        Assert.Contains("[redacted]", fixture.Agent.LastRequest!.Prompt);
        Assert.False(fixture.Agent.LastRequest.Discovery);
        Assert.Equal("object", JsonDocument.Parse(fixture.Agent.LastRequest.ResponseSchema!).RootElement.GetProperty("type").GetString());
        Assert.Equal("Running", runAtRequest);
        Assert.Equal("No findings", run.Status);
        Assert.Contains("[redacted]", run.InputSnapshot);
        Assert.Null(run.Report);
        Assert.Equal("Answer matched the question", run.Assessment!.Rationale);
        Assert.Contains(run.Trace, e => e.Summary.Contains("Receiving the assessment"));
        Assert.DoesNotContain("raw secret response", JsonSerializer.Serialize(run.Trace));
        Assert.Empty(fixture.Read(state.Project.Id).Board.ImproverFindings);
        Assert.Equal(originalResult, fixture.Read(state.Project.Id).Board.Requests[0].Status);
    }

    [Theory]
    [InlineData("{\"report\":null,\"findings\":[]}")]
    [InlineData("{\"assessment\":{\"checked\":\"Intake\",\"rationale\":\"Looks good\",\"limitations\":\"None\",\"evidenceIds\":[\"not-an-event\"]},\"report\":null,\"findings\":[]}")]
    public async Task Clean_review_requires_an_explanation_and_real_evidence(string response)
    {
        var fixture = new Fixture();
        var state = fixture.Add("project", false);
        var service = fixture.Create();
        await service.QueueManualAsync(state.Project.Id, state.Board.Requests[0].Id, default);
        fixture.Agent.OnRun = (_, _) => Task.FromResult(response);
        await service.ProcessOneAsync(default);
        Assert.Equal("Failed", state.Board.ImproverRuns.Single().Status);
    }

    [Fact]
    public async Task Failed_run_retries_as_a_linked_attempt()
    {
        var fixture = new Fixture();
        var state = fixture.Add("project", false);
        var service = fixture.Create();
        await service.QueueManualAsync(state.Project.Id, state.Board.Requests[0].Id, default);
        fixture.Agent.OnRun = (_, _) => Task.FromResult("not json");
        await service.ProcessOneAsync(default);

        var failed = fixture.Read(state.Project.Id).Board.ImproverRuns.Single();
        Assert.Equal("Failed", failed.Status);
        var retryId = await service.RetryAsync(state.Project.Id, failed.Id, default);
        var retry = fixture.Read(state.Project.Id).Board.ImproverRuns.Single(r => r.Id == retryId);
        Assert.Equal("Queued", retry.Status);
        Assert.Equal(failed.Id, retry.ParentRunId);
    }

    [Fact]
    public async Task Finding_requires_evidence_from_the_saved_timeline()
    {
        var fixture = new Fixture();
        var state = fixture.Add("project", false);
        var service = fixture.Create();
        await service.QueueManualAsync(state.Project.Id, state.Board.Requests[0].Id, default);
        fixture.Agent.OnRun = (_, _) => Task.FromResult("""{"report":null,"findings":[{"title":"Finding","expectedWorkflow":"Expected","observedBehavior":"Observed","impact":"Impact","likelyCause":"Cause","uncertainty":"Unknown","smallestFix":"Add a check","target":"project","reproduction":"Replay","successfulControl":"Known good","improvementMeasure":"Defects","rollback":"Remove check","evidenceIds":["not-an-event"]}]}""");

        await service.ProcessOneAsync(default);

        Assert.Equal("Failed", fixture.Read(state.Project.Id).Board.ImproverRuns.Single().Status);
        Assert.Empty(fixture.Read(state.Project.Id).Board.ImproverFindings);
    }

    [Fact]
    public async Task Manual_queue_and_terminal_trigger_share_one_attempt()
    {
        var fixture = new Fixture();
        var state = fixture.Add("project", true);
        state.Board.Requests[0].CompletedAt = DateTimeOffset.UtcNow.AddSeconds(1);
        var service = fixture.Create();

        var first = await service.QueueManualAsync(state.Project.Id, state.Board.Requests[0].Id, default);
        var duplicateClick = await service.QueueManualAsync(state.Project.Id, state.Board.Requests[0].Id, default);
        await service.ScanTerminalAsync(default);

        Assert.Equal(first, duplicateClick);
        Assert.Single(fixture.Read(state.Project.Id).Board.ImproverRuns);
    }

    [Fact]
    public async Task Cancelling_a_running_review_cancels_its_model_request()
    {
        var fixture = new Fixture();
        var state = fixture.Add("project", false);
        var service = fixture.Create();
        await service.QueueManualAsync(state.Project.Id, state.Board.Requests[0].Id, default);
        var run = fixture.Read(state.Project.Id).Board.ImproverRuns.Single();
        var started = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);
        fixture.Agent.OnRun = async (_, ct) =>
        {
            started.SetResult();
            await Task.Delay(Timeout.Infinite, ct);
            return "";
        };
        var processing = service.ProcessOneAsync(default);
        await started.Task;

        await service.CancelAsync(state.Project.Id, run.Id, default);

        Assert.True(await processing);
        Assert.Equal("Cancelled", fixture.Read(state.Project.Id).Board.ImproverRuns.Single().Status);
    }

    private sealed class Fixture
    {
        private readonly Dictionary<Guid, WorkspaceState> states = [];
        private readonly Overview overview = new();
        public readonly Agent Agent = new();

        public WorkspaceState Add(string name, bool enabled, string? text = null)
        {
            var project = Project.Register("test/" + name, "test goal");
            var board = new DeliveryBoard();
            board.Requests.Add(new WorkRequest { Text = text ?? "completed", Summary = "Completed request", Model = "claude-haiku-4.5", Account = "test-user", Status = "Completed", CompletedAt = DateTimeOffset.UtcNow });
            board.History.Add(new Entry("Copilot", "password=do-not-store", DateTimeOffset.UtcNow, RequestId: board.Requests[0].Id));
            board.ConfigureImprover(enabled, "claude-haiku-4.5");
            var state = new WorkspaceState(project, 0, board);
            states.Add(project.Id, state);
            overview.Projects.Add(new(project.Id, project.Name, "test-user", 0, 0, 0, 0, 0, 0, []));
            return state;
        }

        public WorkspaceState Read(Guid id) => states[id];
        public ImproverService Create() => new(new Store(states), overview, Agent, null!, new ImproverActivity());

        private sealed class Store(Dictionary<Guid, WorkspaceState> states) : IDeliveryStore
        {
            public Task<WorkspaceState> LoadAsync(Guid id, CancellationToken ct) => Task.FromResult(states[id]);
            public Task<WorkspaceState> SaveAsync(WorkspaceState state, CancellationToken ct)
            {
                var updated = state with { Version = state.Version + 1 };
                states[state.Project.Id] = updated;
                return Task.FromResult(updated);
            }
            public Task<IReadOnlyList<Guid>> ActiveAsync(CancellationToken ct) => Task.FromResult<IReadOnlyList<Guid>>(states.Keys.ToArray());
        }
    }

    private sealed class Overview : IOverviewStore
    {
        public readonly List<ProjectOverview> Projects = [];
        public Task<IReadOnlyList<ProjectOverview>> ListAsync(bool completed, CancellationToken ct) => Task.FromResult<IReadOnlyList<ProjectOverview>>(Projects);
    }

    private sealed class Agent : IAgentSessions
    {
        public Func<AgentRequest, CancellationToken, Task<string>> OnRun { get; set; } = (_, _) => Task.FromResult("{\"report\":null,\"findings\":[]}");
        public AgentRequest? LastRequest { get; set; }
        public Task<RuntimeInventory> InventoryAsync(string? directory, CancellationToken ct) => throw new NotSupportedException();
        public Task<string> RunAsync(AgentRequest request, CancellationToken ct) => OnRun(request, ct);
    }
}
