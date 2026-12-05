namespace Harness.Application.Runtime;

public interface IRuntimeProbe
{
    /// <summary>Checks local transport only. Never requests inference or creates a cloud task.</summary>
    Task<bool> PingAsync(CancellationToken cancellationToken);
}
