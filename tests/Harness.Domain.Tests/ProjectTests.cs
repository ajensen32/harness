using Harness.Domain.Projects;

namespace Harness.Domain.Tests;

public class ProjectTests
{
    [Theory]
    [InlineData("missing-owner")]
    [InlineData("org/..")]
    [InlineData("who/repo/extra")]
    [InlineData("https://github.com/org/repo")]
    public void EnforcesRepositoryIdentity(string invalid) =>
        Assert.Throws<ArgumentException>(() => Project.Register(invalid, "A goal"));

    [Fact]
    public void NormalizesNamesAndRequiresAnOutcome()
    {
        var project = Project.Register(" Org/Repo ", " Improve search ");
        Assert.Equal("org/repo", project.Repository);
        Assert.Equal("Improve search", project.Goal);
        Assert.Throws<ArgumentException>(() => Project.Register("org/repo", " "));
        Assert.Throws<ArgumentOutOfRangeException>(() => Project.Register("org/repo", new string('x', 1001)));
    }
}
