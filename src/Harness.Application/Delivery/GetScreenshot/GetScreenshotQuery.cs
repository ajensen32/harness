using Mediator;

namespace Harness.Application.Delivery.GetScreenshot;

public sealed record GetScreenshotQuery(Guid ProjectId, Guid ImageId) : IQuery<byte[]>;
