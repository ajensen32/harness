using System.Collections.Concurrent;
using Harness.Domain.Delivery;

namespace Harness.Application.Delivery;

public sealed class ActiveTurns
{
    private readonly ConcurrentDictionary<Guid, ChatTurn> turns = new();

    public ChatTurn Start(Guid project)
    {
        var turn = new ChatTurn();
        if (!turns.TryAdd(project, turn)) throw new DeliveryConflict("Another chat is active for this project.");
        return turn;
    }

    public ChatTurn Get(Guid project, Guid id) =>
        turns.TryGetValue(project, out var turn) && turn.Id == id ? turn :
            throw new DeliveryConflict("This turn is no longer active. Send your note as a new message.");

    public void Finish(Guid project, ChatTurn turn)
    {
        turns.TryRemove(new KeyValuePair<Guid, ChatTurn>(project, turn));
        turn.Complete();
    }
}
