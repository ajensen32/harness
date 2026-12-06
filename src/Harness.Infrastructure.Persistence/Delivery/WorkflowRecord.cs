namespace Harness.Infrastructure.Persistence.Delivery;

internal sealed class WorkflowRecord
{
    public Guid ProjectId { get; init; }
    public required string Kind { get; init; }
    public int Position { get; init; }
    public required string Payload { get; set; }
}
