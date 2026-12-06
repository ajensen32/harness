using Mediator;

namespace Harness.Application.Delivery.CaptureScreenshot;

public sealed record CaptureScreenshotCommand(Guid ProjectId, long Version, bool Confirm, bool Mobile = false,
    string? Url = null, Guid? ItemId = null, string? File = null, string? Head = null) : ICommand<WorkspaceState>;
