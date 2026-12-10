using System.Text.RegularExpressions;
using Xunit;

namespace Ikehack.Tests;

/// La vérification GitHub Actions doit continuer à lancer la suite de tests dans les deux
/// configurations, en lecture seule et avec des actions épinglées sur un commit.
public class CiWorkflowTests
{
    private static string Workflow() =>
        File.ReadAllText(Path.Combine(TestHelpers.RepoRoot(), ".github", "workflows", "tests.yml"));

    [Fact]
    public void Runs_tests_on_push_and_pull_request()
    {
        string wf = Workflow();
        Assert.Matches(@"(?m)^\s*push:", wf);
        Assert.Matches(@"(?m)^\s*pull_request:", wf);
        Assert.Contains("dotnet test tests/Ikehack.Tests", wf);
    }

    [Fact]
    public void Covers_debug_and_release()
    {
        string wf = Workflow();
        Assert.Matches(@"configuration:\s*\[\s*Debug\s*,\s*Release\s*\]", wf);
        Assert.Contains("-c ${{ matrix.configuration }}", wf);
    }

    [Fact]
    public void Is_read_only_and_uses_locked_restore()
    {
        string wf = Workflow();
        Assert.Matches(@"(?m)^permissions:\s*\n\s+contents:\s*read\s*$", wf);
        Assert.DoesNotContain("write", Regex.Match(wf, @"(?ms)^permissions:.*?^\S").Value);
        Assert.Contains("--locked-mode", wf);
        Assert.Contains("persist-credentials: false", wf);
    }

    [Fact]
    public void Actions_are_pinned_to_a_commit()
    {
        var uses = Regex.Matches(Workflow(), @"uses:\s*([^\s#]+)").Select(m => m.Groups[1].Value).ToList();
        Assert.NotEmpty(uses);
        foreach (string u in uses)
            Assert.Matches(@"^[\w.-]+/[\w.-]+@[0-9a-f]{40}$", u);
    }
}
