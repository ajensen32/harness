namespace Harness.Web;

internal sealed class DeliveryWorkerOptions
{
    public const string Section = "Harness:Worker";
    public int TickSeconds { get; init; } = 4;
    public int PollSeconds { get; init; } = 60;
}
