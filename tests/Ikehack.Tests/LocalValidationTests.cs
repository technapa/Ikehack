using Xunit;

namespace Ikehack.Tests;

public class LocalValidationTests
{
    private static readonly string GitHub = Path.Combine(TestHelpers.RepoRoot(), ".github");

    [Fact]
    public void No_github_actions_workflows()
    {
        string directory = Path.Combine(GitHub, "workflows");
        if (Directory.Exists(directory))
            Assert.DoesNotContain(Directory.EnumerateFiles(directory),
                file => Path.GetExtension(file).ToLowerInvariant() is ".yml" or ".yaml");
    }

    [Theory]
    [InlineData("dependabot.yml")]
    [InlineData("dependabot.yaml")]
    public void No_dependabot_version_updates(string file)
    {
        Assert.False(File.Exists(Path.Combine(GitHub, file)), file);
    }
}
