namespace Harness.Application.Delivery;

public sealed record RemoteBase(long RepositoryId, string Branch, string Sha);
public sealed record RemoteTask(string Id, string State, int? Pull);
public interface ICloudTasks
{
    Task<RemoteBase> ResolveAsync(string repository, string account, CancellationToken ct);
    Task<RemoteTask> SubmitAsync(string repository, string account, string model, string branch, string prompt, CancellationToken ct);
    Task<RemoteTask> ReadAsync(string repository, string account, string id, CancellationToken ct);
}
