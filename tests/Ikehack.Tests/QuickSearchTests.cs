using System.Text.RegularExpressions;
using Xunit;

namespace Ikehack.Tests;

/// Recette du 2026-12-10, test 5 : la recherche par code article ne faisait rien
/// (le catalogue ne contient aucun numéro d'article). Le champ du haut cherche
/// désormais par nom / dimensions et explique quand rien ne correspond.
public class QuickSearchTests
{
    private static string Read(params string[] parts) => File.ReadAllText(Path.Combine(new[] { TestHelpers.RepoRoot() }.Concat(parts).ToArray()));

    [Fact]
    public void Top_field_no_longer_promises_article_codes()
    {
        string html = Read("Assets", "index.html");
        Assert.DoesNotMatch(new Regex(@"\d{3}\.\d{3}\.\d{2}"), html);
        Assert.DoesNotContain("Code article", html);
        Assert.Contains("Nom, dimensions ou lien IKEA", html);

        foreach (var doc in new[] { "README.md" })
            Assert.DoesNotContain("202.758.85", Read(doc));
    }

    [Fact]
    public void Lookup_uses_the_catalog_filter_and_reports_no_match()
    {
        string js = Read("Assets", "app.js");
        Assert.DoesNotContain("codeMod", js);
        // Filtre par mots, sans accents ni casse.
        Assert.Matches(new Regex(@"function matchesQuery\(item, query\)[\s\S]{0,400}tokens\.every"), js);
        Assert.Contains("normalize(\"NFD\")", js);
        // Message clair quand rien ne correspond, et cas particulier du code article.
        Assert.Contains("Aucun meuble ne correspond", js);
        Assert.Contains("Les codes article seuls ne sont pas reconnus", js);
    }

    [Fact]
    public void Ikea_product_link_is_read_offline_and_only_for_ikea_hosts()
    {
        string js = Read("Assets", "app.js");
        var fn = Regex.Match(js, @"function parseIkeaProductLink\(text\) \{[\s\S]*?\n  \}");
        Assert.True(fn.Success);
        // Hôte ikea.* obligatoire, chemin /p/<nom>-<8 chiffres>.
        Assert.Contains(@"ikea\.[a-z.]+", fn.Value);
        Assert.Contains(@"p\/([a-z0-9-]+?)-s?\d{8}", fn.Value);
        // Lecture du lien uniquement : aucune requête réseau ni navigation.
        Assert.DoesNotContain("fetch(", fn.Value);
        Assert.DoesNotContain("location", fn.Value);
        Assert.DoesNotContain("postMessage", fn.Value);
        Assert.Contains("Lien IKEA reconnu", js);
    }

    [Fact]
    public void Status_message_is_written_as_text_not_html()
    {
        string js = Read("Assets", "app.js");
        var fn = Regex.Match(js, @"function showStatusMessage\(text, kind\) \{[\s\S]*?\n  \}");
        Assert.True(fn.Success);
        Assert.Contains("textContent = text", fn.Value);
        Assert.DoesNotContain("innerHTML", fn.Value);
    }

    [Fact]
    public void Manual_test_matches_the_new_search()
    {
        var test = Ikehack.ManualTestCatalog.All.Single(t => t.Id == "recherche");
        Assert.Contains("nom", test.Title);
        Assert.Contains(test.Steps, s => s.Contains("BILLY 80x202"));
    }
}
