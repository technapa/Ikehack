using System.Text.Json;
using System.Text.RegularExpressions;
using Ikehack;
using Xunit;

namespace Ikehack.Tests;

/// Recette du 2026-12-10, test 4 : en thème sombre, la zone 3D et la barre de titre restaient claires.
public class DarkThemeTests
{
    private static string Asset(string name) => File.ReadAllText(Path.Combine(TestHelpers.RepoRoot(), "Assets", name));

    [Theory]
    [InlineData("{\"action\":\"set_theme\",\"dark\":true}", true)]
    [InlineData("{\"action\":\"set_theme\",\"dark\":false}", false)]
    [InlineData("{\"action\":\"set_theme\",\"dark\":\"true\"}", null)]
    [InlineData("{\"action\":\"set_theme\",\"dark\":1}", null)]
    [InlineData("{\"action\":\"set_theme\"}", null)]
    [InlineData("[true]", null)]
    public void Set_theme_message_is_strictly_parsed(string json, bool? expected)
    {
        using var doc = JsonDocument.Parse(json);
        Assert.Equal(expected, WindowTheme.ParseSetTheme(doc.RootElement));
    }

    [Fact]
    public void Window_background_follows_the_page_palette()
    {
        Assert.Equal("#16191E", WindowTheme.BackgroundFor(true));
        Assert.Equal("#EEF1F5", WindowTheme.BackgroundFor(false));
        // Mêmes couleurs que le canevas de la page (--bg) en clair et en sombre.
        string css = Asset("styles.css");
        Assert.Contains("--bg: #eef1f5", css);
        Assert.Contains("--bg: #16191e", css);
    }

    [Fact]
    public void Dark_theme_darkens_the_3d_stage_and_keeps_lines_readable()
    {
        string css = Asset("styles.css");
        Assert.Matches(new Regex(@"\[data-theme=""dark""\]\s*\.stage-wrapper\s*\{[^}]*background:[^}]*#1", RegexOptions.Singleline), css);
        Assert.Matches(new Regex(@"\[data-theme=""dark""\]\s*\.stage-canvas[^{]*\{[^}]*filter:\s*invert", RegexOptions.Singleline), css);
    }

    [Fact]
    public void Theme_toggle_tells_the_windows_host()
    {
        string js = Asset("app.js");
        Assert.Matches(new Regex(@"btn-theme-toggle[\s\S]{0,600}action:\s*""set_theme""\s*,\s*dark:"), js);

        string host = File.ReadAllText(Path.Combine(TestHelpers.RepoRoot(), "MainWindow.xaml.cs"));
        Assert.Contains("case \"set_theme\":", host);
        Assert.Contains("WindowTheme.ParseSetTheme(root)", host);
    }
}
