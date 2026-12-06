namespace Harness.Application.Delivery;

public interface ICopilotLogin
{
    Task<bool> ConnectAsync(CancellationToken ct);
}
