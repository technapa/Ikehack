using System.Text.Json;
using System.Text.RegularExpressions;
using Xunit;

namespace Ikehack.Tests;

/// Recette du 2026-12-10 : les étapes (en anglais, générées par Bygga) étaient lues avec une voix française.
/// Les étapes sont désormais traduites (Assets/i18n/steps-fr.json) et chaque texte est lu dans sa langue.
public class StepTranslationTests
{
    private static readonly Regex Placeholder = new(@"\{\d+\}");

    private static string AssetPath(params string[] parts) =>
        Path.Combine(new[] { TestHelpers.RepoRoot(), "Assets" }.Concat(parts).ToArray());

    private static Dictionary<string, string> LoadMap()
    {
        using var doc = JsonDocument.Parse(File.ReadAllText(AssetPath("i18n", "steps-fr.json")));
        Assert.Equal(JsonValueKind.Object, doc.RootElement.ValueKind);
        var map = new Dictionary<string, string>();
        foreach (var p in doc.RootElement.EnumerateObject())
        {
            Assert.Equal(JsonValueKind.String, p.Value.ValueKind);
            map[p.Name] = p.Value.GetString()!;
        }
        return map;
    }

    private static string Sorted(string s) => string.Join(",", Placeholder.Matches(s).Select(m => m.Value).OrderBy(v => v));

    [Fact]
    public void Translation_file_covers_the_catalog()
    {
        var map = LoadMap();
        Assert.True(map.Count >= 25000, $"seulement {map.Count} phrases traduites");
        Assert.Equal("Fixez-le au mur", map["Fix it to the wall"]);
        Assert.Equal("Verrouillez les excentriques", map["Lock the cam locks"]);
    }

    [Fact]
    public void Every_translation_keeps_its_number_placeholders_and_holds_no_markup()
    {
        foreach (var (en, fr) in LoadMap())
        {
            Assert.False(string.IsNullOrWhiteSpace(fr), en);
            Assert.True(Sorted(en) == Sorted(fr), $"marqueurs différents : « {en} » → « {fr} »");
            Assert.DoesNotContain('<', fr);
            Assert.DoesNotContain('>', fr);
            // Les clés sont des modèles : aucun chiffre en clair (ils sont remplacés par {0}, {1}…).
            Assert.DoesNotMatch(new Regex(@"\d(?![^{]*\})"), Placeholder.Replace(en, ""));
        }
    }

    [Fact]
    public void Page_translates_steps_as_text_and_speaks_each_in_its_language()
    {
        string js = File.ReadAllText(AssetPath("app.js"));
        // Même découpage des nombres que celui qui a produit les clés du fichier.
        Assert.Contains(@"const STEP_NUMBER = /\d+(?:\.\d+)?/g;", js);
        Assert.Contains("fetch(\"i18n/steps-fr.json\")", js);

        var setter = Regex.Match(js, @"function setStepText\(el, text\) \{[\s\S]*?\n  \}");
        Assert.True(setter.Success);
        Assert.Contains("el.textContent = t.text", setter.Value);
        Assert.DoesNotContain("innerHTML", setter.Value);

        var speak = Regex.Match(js, @"function speakCurrentStep\(\) \{[\s\S]*?\n  \}");
        Assert.True(speak.Success);
        Assert.Contains("dataset.lang === \"en\" ? \"en-US\" : \"fr-FR\"", speak.Value);
        Assert.DoesNotContain("utter.lang = \"fr-FR\"", speak.Value);
    }

    [Fact]
    public void Content_security_policy_still_allows_only_same_origin_fetch()
    {
        string html = File.ReadAllText(AssetPath("index.html"));
        Assert.Contains("connect-src 'self' data: blob:;", html);
    }
}
