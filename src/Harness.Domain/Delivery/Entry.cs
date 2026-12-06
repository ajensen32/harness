namespace Harness.Domain.Delivery;

public sealed record Entry(string Role, string Text, DateTimeOffset At, TurnStep[]? Steps = null, string? Model = null);
