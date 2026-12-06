namespace Harness.Infrastructure.Persistence.Delivery;

internal sealed class BoardRow
{
    public Guid ProjectId { get; init; }
    public long Version { get; set; }
    public required string Document { get; set; }
    public bool BackgroundPending { get; set; }
    public bool Active { get; set; }
}
