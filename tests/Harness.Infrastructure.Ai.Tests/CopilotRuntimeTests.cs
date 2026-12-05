using Harness.Infrastructure.Ai;

namespace Harness.Infrastructure.Ai.Tests;

public class CopilotRuntimeTests
{
    [Fact]
    public async Task LocalSdkEchoesChallengeWithoutUsingAModel()
    {
        var probe = new CopilotRuntimeProbe();
        await Assert.ThrowsAnyAsync<OperationCanceledException>(() => probe.PingAsync(new CancellationToken(true)));
        Assert.True(await probe.PingAsync(default));
    }
}
