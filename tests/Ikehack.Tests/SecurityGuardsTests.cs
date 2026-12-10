using Ikehack;
using Xunit;

namespace Ikehack.Tests;

/// Audit S-03 (pont), S-04 (afficher dans le dossier), S-05 (CSP), S-06 (F12), S-07 (limites).
public class SecurityGuardsTests
{
    // ---- S-03 ----
    [Theory]
    [InlineData("https://ikehack.local/index.html", true)]
    [InlineData("https://IKEHACK.LOCAL/app.js", true)]
    [InlineData("https://ikehack.local.evil.com/index.html", false)]
    [InlineData("http://ikehack.local/index.html", false)]
    [InlineData("https://evil.com/?u=https://ikehack.local/", false)]
    [InlineData("file:///C:/Windows/win.ini", false)]
    [InlineData("", false)]
    [InlineData(null, false)]
    public void Only_app_origin_is_trusted(string? uri, bool expected)
    {
        Assert.Equal(expected, SecurityGuards.IsAppUri(uri));
    }

    // ---- S-04 ----
    [Fact]
    public void Reveal_accepts_only_last_exported_file()
    {
        string last = Path.GetFullPath(@"C:\App\Ikehack\Exports\kallax.stl");
        Assert.True(SecurityGuards.IsAllowedRevealPath(@"C:\App\Ikehack\Exports\kallax.stl", last));
        Assert.True(SecurityGuards.IsAllowedRevealPath(@"c:\app\ikehack\exports\KALLAX.stl", last));
        Assert.False(SecurityGuards.IsAllowedRevealPath(@"C:\Windows\System32\calc.exe", last));
        Assert.False(SecurityGuards.IsAllowedRevealPath(@"C:\App\Ikehack\Exports\autre.stl", last));
        Assert.False(SecurityGuards.IsAllowedRevealPath(@"C:\App\Ikehack\Exports\kallax.stl", null));
        Assert.False(SecurityGuards.IsAllowedRevealPath("", last));
        Assert.False(SecurityGuards.IsAllowedRevealPath(null, last));
        Assert.False(SecurityGuards.IsAllowedRevealPath("bad\0path", last));
    }

    // ---- S-07 ----
    [Fact]
    public void Valid_plan_passes_limits()
    {
        Assert.Null(SecurityGuards.CheckPlanLimits(TestHelpers.SamplePlan(), 1.0));
        Assert.Null(SecurityGuards.CheckPlanLimits(TestHelpers.SamplePlan(), 0.01));
    }

    [Theory]
    [InlineData(0.0)]
    [InlineData(0.009)]
    [InlineData(1.01)]
    [InlineData(double.NaN)]
    [InlineData(double.PositiveInfinity)]
    public void Scale_out_of_bounds_is_rejected(double scale)
    {
        Assert.NotNull(SecurityGuards.CheckPlanLimits(TestHelpers.SamplePlan(), scale));
    }

    [Theory]
    [InlineData(double.NaN)]
    [InlineData(double.PositiveInfinity)]
    [InlineData(20001)]
    [InlineData(-20001)]
    public void Part_size_out_of_bounds_is_rejected(double size)
    {
        var plan = TestHelpers.SamplePlan();
        plan.Parts[0].Size = new[] { 10, size, 10 };
        Assert.NotNull(SecurityGuards.CheckPlanLimits(plan, 1.0));
    }

    [Theory]
    [InlineData(-1)]
    [InlineData(20001)]
    public void Part_quantity_out_of_bounds_is_rejected(int qty)
    {
        var plan = TestHelpers.SamplePlan();
        plan.Parts[0].Qty = qty;
        Assert.NotNull(SecurityGuards.CheckPlanLimits(plan, 1.0));
    }

    [Fact]
    public void Too_many_elements_is_rejected()
    {
        var plan = TestHelpers.SamplePlan();
        for (int i = 0; i < SecurityGuards.MaxPlanElements; i++)
            plan.Items.Add(new PlacedItem { Key = "x" + i, Kind = "part", Ref = "p0" });
        Assert.NotNull(SecurityGuards.CheckPlanLimits(plan, 1.0));
    }

    // ---- S-06 ----
    [Fact]
    public void DevTools_are_off_outside_debug_builds()
    {
#if DEBUG
        Assert.True(SecurityGuards.DevToolsEnabled);
#else
        Assert.False(SecurityGuards.DevToolsEnabled);
#endif
    }

    // ---- S-05 ----
    [Fact]
    public void Index_page_keeps_a_strict_content_security_policy()
    {
        string html = File.ReadAllText(Path.Combine(TestHelpers.RepoRoot(), "Assets", "index.html"));
        var m = System.Text.RegularExpressions.Regex.Match(html,
            "<meta\\s+http-equiv=\"Content-Security-Policy\"\\s+content=\"([^\"]+)\"",
            System.Text.RegularExpressions.RegexOptions.IgnoreCase);
        Assert.True(m.Success, "balise CSP absente de index.html");

        string csp = m.Groups[1].Value;
        Assert.Contains("default-src 'self'", csp);
        Assert.Contains("script-src 'self';", csp);
        Assert.Contains("object-src 'none'", csp);
        Assert.Contains("base-uri 'none'", csp);
        Assert.Contains("frame-src 'none'", csp);
        Assert.DoesNotContain("unsafe-eval", csp);
        Assert.DoesNotContain("http:", csp);
        Assert.DoesNotContain("https:", csp);
        Assert.DoesNotContain("*", csp);
    }

    [Fact]
    public void Index_page_loads_no_external_script()
    {
        string html = File.ReadAllText(Path.Combine(TestHelpers.RepoRoot(), "Assets", "index.html"));
        Assert.DoesNotMatch("<script[^>]+src=\"(https?:)?//", html);
    }
}
