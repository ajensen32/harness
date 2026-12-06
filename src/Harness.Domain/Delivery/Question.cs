namespace Harness.Domain.Delivery;

public sealed record Question(Guid Id, string Text, DateTimeOffset Created, string? Answer = null, string? Recommendation = null, bool Automatic = false, int? AnswerRevision = null);
