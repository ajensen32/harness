using System.Text.RegularExpressions;

namespace Harness.Infrastructure.Workspace.Tests;

public class GitHubReadTests
{
    [LivePullFact]
    [Trait("Category", "GitHubRead")]
    public async Task ReadPullWithExistingDesktopCredentials()
    {
        var url = Environment.GetEnvironmentVariable("HARNESS_TEST_PR")!;
        var match = Regex.Match(url, @"^https://github\.com/([\w.-]+/[\w.-]+)/pull/(\d+)$");
        Assert.True(match.Success);
        using var timeout = new CancellationTokenSource(TimeSpan.FromMinutes(1));
        var workspace = new LocalWorkspace([], Path.GetTempPath());
        var evidence = await workspace.InspectPullAsync(match.Groups[1].Value, int.Parse(match.Groups[2].Value), timeout.Token);
        Assert.Equal(url, evidence.PullRequest);
        Assert.Matches("^[0-9a-f]{40}$", evidence.Head!);
        Assert.Contains("files", evidence.Summary);
        Assert.NotEmpty(evidence.Diff);
    }

    private sealed class LivePullFactAttribute : FactAttribute
    {
        public LivePullFactAttribute()
        {
            if (string.IsNullOrWhiteSpace(Environment.GetEnvironmentVariable("HARNESS_TEST_PR")))
                Skip = "A live GitHub read requires HARNESS_TEST_PR.";
        }
    }
}
