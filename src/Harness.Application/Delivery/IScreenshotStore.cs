using Harness.Domain.Delivery;

namespace Harness.Application.Delivery;

public sealed record StaticPreview(string Repository, string Account, string Head, string Path);

public interface IScreenshotStore
{
    Task CaptureAsync(Guid project, Screenshot image, StaticPreview? preview, CancellationToken ct);
    Task<byte[]> ReadAsync(Guid project, Guid image, CancellationToken ct);
    void Discard(Guid project, Guid image);
}
