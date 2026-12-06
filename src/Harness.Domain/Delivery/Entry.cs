namespace Harness.Domain.Delivery;

public sealed record Entry(string Role, string Text, DateTimeOffset At, TurnStep[]? Steps = null, string? Model = null,
    Guid[]? QuestionIds = null, string? CaptureUrl = null, Screenshot? Screenshot = null, string? ResumeMode = null, Guid? RequestId = null);
