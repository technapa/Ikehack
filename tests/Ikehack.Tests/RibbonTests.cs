using System.Text.RegularExpressions;
using Xunit;

namespace Ikehack.Tests;

/// Recette du 2026-12-11 : le bouton .OBJ était coupé à droite du ruban (fenêtre < 1600 px)
/// et n'avait pas l'allure d'un bouton.
public class RibbonTests
{
    private static string Asset(string name) => File.ReadAllText(Path.Combine(TestHelpers.RepoRoot(), "Assets", name));

    private static string Ribbon()
    {
        string html = Asset("index.html");
        var m = Regex.Match(html, @"<nav class=""ribbon"">[\s\S]*?</nav>");
        Assert.True(m.Success);
        return m.Value;
    }

    [Fact]
    public void Obj_export_is_a_styled_button_next_to_the_other_mesh_exports()
    {
        string ribbon = Ribbon();
        Assert.Matches(new Regex(@"<button class=""rbtn rbtn-cad"" id=""rbtn-export-obj"""), ribbon);
        int zip = ribbon.IndexOf("id=\"rbtn-export-zip\"", StringComparison.Ordinal);
        int obj = ribbon.IndexOf("id=\"rbtn-export-obj\"", StringComparison.Ordinal);
        int step = ribbon.IndexOf("id=\"rbtn-export-step\"", StringComparison.Ordinal);
        Assert.True(zip < obj && obj < step, "le bouton .OBJ doit suivre .ZIP, dans le groupe maillage");
    }

    [Fact]
    public void Every_ribbon_button_has_a_long_and_a_short_label_and_a_tooltip()
    {
        var buttons = Regex.Matches(Ribbon(), @"<button[^>]*>[\s\S]*?</button>");
        Assert.True(buttons.Count >= 14);
        foreach (Match b in buttons)
        {
            Assert.Contains("title=\"", b.Value);
            Assert.Contains("class=\"rbtn-long\"", b.Value);
            Assert.Contains("class=\"rbtn-short\"", b.Value);
        }
    }

    [Fact]
    public void Ribbon_adapts_to_narrow_windows_instead_of_hiding_buttons()
    {
        string css = Asset("styles.css");
        Assert.Matches(new Regex(@"\.ribbon \{[^}]*overflow-x: auto"), css);
        Assert.Contains("@media (max-width: 1699px)", css);
        Assert.Contains("@media (max-width: 1099px)", css);
        Assert.Matches(new Regex(@"\.rbtn-short \{ display: none; \}"), css);
    }
}
