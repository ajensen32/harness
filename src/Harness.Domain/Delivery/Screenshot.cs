namespace Harness.Domain.Delivery;

public sealed record Screenshot(Guid Id, string Source, bool Mobile, Guid? ItemId = null, string? Head = null);
