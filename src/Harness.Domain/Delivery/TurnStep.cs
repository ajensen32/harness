namespace Harness.Domain.Delivery;

// Store display metadata only. Raw tool arguments, results and internal reasoning stay out of the trace.
public sealed record TurnStep(string Kind, string Text, DateTimeOffset At, string? CallId = null);
