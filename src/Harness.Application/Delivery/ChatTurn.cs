using System.Threading.Channels;
using Harness.Domain.Delivery;
using Harness.Application.Workspace;

namespace Harness.Application.Delivery;

public sealed class ChatTurn
{
    private readonly CancellationTokenSource stop = new();
    public CancellationToken StopToken => stop.Token;
    public Task StopAsync() => stop.CancelAsync();

    private readonly Channel<TurnStep> updates = Channel.CreateBounded<TurnStep>(2048);
    private readonly TaskCompletionSource ready = new(TaskCreationOptions.RunContinuationsAsynchronously);
    private readonly SemaphoreSlim gate = new(1);
    private readonly List<TurnStep> trace = [];
    private readonly List<Entry> additions = [];
    private Func<string, CancellationToken, Task>? send;
    private volatile bool ended;
    private int overflow;

    public Action<TurnStep>? Observer { private get; init; }
    public Guid Id { get; } = Guid.NewGuid();
    public ChannelReader<TurnStep> Updates => updates.Reader;
    public IReadOnlyList<Entry> Additions => additions;
    public TurnStep[] Trace { get { lock (trace) return trace.ToArray(); } }
    public bool Truncated => Volatile.Read(ref overflow) != 0;

    public void Report(string kind, string text, string? callId = null)
    {
        if (string.IsNullOrEmpty(text)) return;
        var step = new TurnStep(kind, kind == "delta" ? text : text[..Math.Min(180, text.Length)], DateTimeOffset.UtcNow, callId);
        if (Observer is { } observe) { observe(step); return; }
        lock (trace)
        {
            if (kind != "delta" && trace.Count < 128) trace.Add(step);
            if (!updates.Writer.TryWrite(step)) Interlocked.Exchange(ref overflow, 1);
        }
    }

    public void EnableSteering(Func<string, CancellationToken, Task> deliver)
    {
        send = deliver;
        ready.TrySetResult();
    }

    public async Task AddAsync(string text, CancellationToken ct)
    {
        using var deadline = CancellationTokenSource.CreateLinkedTokenSource(ct);
        deadline.CancelAfter(TimeSpan.FromSeconds(40));
        try
        {
            await ready.Task.WaitAsync(deadline.Token);
            await gate.WaitAsync(deadline.Token);
            try
            {
                if (ended || send == null) throw new DeliveryConflict("This turn finished. Send your note as a new message.");
                if (additions.Count >= 8) throw new DeliveryConflict("This turn has eight additions. Send a follow-up when it finishes.");
                await send(text, deadline.Token);
                additions.Add(new("You", text, DateTimeOffset.UtcNow));
                Report("context", "Additional context sent to Copilot");
            }
            finally { gate.Release(); }
        }
        catch (Exception e) when (e is not DeliveryConflict && !ct.IsCancellationRequested)
        {
            throw new WorkspaceException("Could not confirm delivery. Your note is still in the composer.");
        }
    }

    public async Task EndSteeringAsync()
    {
        ended = true;
        ready.TrySetResult();
        await gate.WaitAsync();
        send = null;
        gate.Release();
    }

    public void Complete()
    {
        ended = true;
        ready.TrySetResult();
        updates.Writer.TryComplete();
    }
}
