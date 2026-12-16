using System.Text.RegularExpressions;
using Xunit;

namespace Ikehack.Tests;

/// La fiche GitHub (README) ne doit pointer vers aucune image ni aucun fichier local manquant,
/// et les fichiers de licence exigés pour la diffusion open source doivent rester présents.
public class RepositoryDocsTests
{
    private static readonly string Root = TestHelpers.RepoRoot();

    [Theory]
    [InlineData("README.md")]
    [InlineData("docs/ARCHITECTURE.md")]
    [InlineData("docs/VALIDATION.md")]
    [InlineData("docs/ATELIER.md")]
    public void Local_images_and_links_exist(string document)
    {
        string path = Path.Combine(Root, document);
        string directory = Path.GetDirectoryName(path)!;
        var targets = Regex.Matches(File.ReadAllText(path), "(?:src=\"|\\]\\()([^\")#]+)")
            .Select(m => m.Groups[1].Value.Trim())
            .Where(t => !t.StartsWith("http", StringComparison.OrdinalIgnoreCase) && !t.StartsWith("mailto:", StringComparison.OrdinalIgnoreCase))
            .Distinct()
            .ToList();

        Assert.NotEmpty(targets);
        var missing = targets.Where(t => !File.Exists(Path.Combine(directory, t))).ToList();
        Assert.True(missing.Count == 0, "Fichiers manquants : " + string.Join(", ", missing));
    }

    [Fact]
    public void Readme_shows_the_current_app_screenshots()
    {
        string readme = File.ReadAllText(Path.Combine(Root, "README.md"));
        Assert.Contains("docs/screenshots/01-studio.png", readme);
        Assert.DoesNotContain("tnikea", readme, StringComparison.OrdinalIgnoreCase);
    }

    /// L'ancien nom TNIkea ne doit plus apparaître dans le code livré avec l'appli
    /// (sources C#, projet et fichiers Assets copiés dans le zip de la release).
    [Fact]
    public void Shipped_files_do_not_mention_the_old_name()
    {
        var files = Directory.GetFiles(Path.Combine(Root, "Assets"), "*", SearchOption.AllDirectories)
            .Concat(Directory.GetFiles(Root, "*.cs"))
            .Concat(Directory.GetFiles(Root, "*.xaml"))
            .Concat(Directory.GetFiles(Root, "*.csproj"))
            .Where(f => !f.EndsWith(".ico", StringComparison.OrdinalIgnoreCase) && !f.EndsWith(".png", StringComparison.OrdinalIgnoreCase));

        var offenders = files.Where(f => File.ReadAllText(f).Contains("tnikea", StringComparison.OrdinalIgnoreCase))
            .Select(f => Path.GetRelativePath(Root, f))
            .ToList();
        Assert.True(offenders.Count == 0, "Ancien nom TNIkea trouvé dans : " + string.Join(", ", offenders));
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
