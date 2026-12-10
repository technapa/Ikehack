using System.Text.RegularExpressions;
using Xunit;

namespace Ikehack.Tests;

/// La fiche GitHub (README) ne doit pointer vers aucune image ni aucun fichier local manquant,
/// et les fichiers de licence exigés pour la diffusion open source doivent rester présents.
public class RepositoryDocsTests
{
    private static readonly string Root = TestHelpers.RepoRoot();

    [Fact]
    public void Readme_local_images_and_links_exist()
    {
        string readme = File.ReadAllText(Path.Combine(Root, "README.md"));
        var targets = Regex.Matches(readme, "(?:src=\"|\\]\\()([^\")#]+)")
            .Select(m => m.Groups[1].Value.Trim())
            .Where(t => !t.StartsWith("http", StringComparison.OrdinalIgnoreCase) && !t.StartsWith("mailto:", StringComparison.OrdinalIgnoreCase))
            .Distinct()
            .ToList();

        Assert.NotEmpty(targets);
        var missing = targets.Where(t => !File.Exists(Path.Combine(Root, t.Replace('/', Path.DirectorySeparatorChar)))).ToList();
        Assert.True(missing.Count == 0, "Fichiers manquants : " + string.Join(", ", missing));
    }

    [Fact]
    public void Readme_shows_the_current_app_screenshots()
    {
        string readme = File.ReadAllText(Path.Combine(Root, "README.md"));
        Assert.Contains("docs/screenshots/01-studio.png", readme);
        Assert.DoesNotContain("tnikea", readme, StringComparison.OrdinalIgnoreCase);
    }

    [Theory]
    [InlineData("LICENSE")]
    [InlineData("THIRD-PARTY-NOTICES.md")]
    [InlineData("SECURITY.md")]
    public void Open_source_files_are_present(string file)
    {
        Assert.True(File.Exists(Path.Combine(Root, file)), file + " manquant");
    }
}
