using System.Diagnostics;
using Ikehack;

namespace Ikehack.Tests;

internal static class TestHelpers
{
    /// Dossier racine du dépôt (celui qui contient Ikehack.csproj).
    public static string RepoRoot()
    {
        var dir = new DirectoryInfo(AppContext.BaseDirectory);
        while (dir != null && !File.Exists(Path.Combine(dir.FullName, "Ikehack.csproj")))
            dir = dir.Parent;
        return dir?.FullName ?? throw new InvalidOperationException("Ikehack.csproj introuvable");
    }

    public static string NewTempDir()
    {
        string d = Path.Combine(Path.GetTempPath(), "IkehackTests_" + Guid.NewGuid().ToString("N"));
        Directory.CreateDirectory(d);
        return d;
    }

    /// Petit meuble valide (deux panneaux) dont on peut choisir le nom et la variante.
    public static PlanData SamplePlan(string name = "KALLAX", string variant = "Shelving unit, 2 x 2") => new()
    {
        Slug = "test-model",
        Name = name,
        Variant = variant,
        Parts = new List<PartDef>
        {
            new() { Id = "p0", Label = "A", Name = "Side panel", Size = new double[] { 38, 770, 390 }, Qty = 2 },
            new() { Id = "p1", Label = "B", Name = "Top panel", Size = new double[] { 694, 38, 390 }, Qty = 1 },
        },
        Items = new List<PlacedItem>
        {
            new() { Key = "i0", Kind = "part", Ref = "p0", Pos = new double[] { -366, 385, 0 }, Rot = new double[] { 0, 0, 0 } },
            new() { Key = "i1", Kind = "part", Ref = "p0", Pos = new double[] { 366, 385, 0 }, Rot = new double[] { 0, 0, 0 } },
            new() { Key = "i2", Kind = "part", Ref = "p1", Pos = new double[] { 0, 751, 0 }, Rot = new double[] { 0, 0, 0 } },
        },
    };

    public static ExportOptions Options() =>
        new() { Scale = 1.0, IncludeHoles = true, IncludeHardware = true, ZUpOrientation = true };

    /// Lance Python (si présent) avec un script donné ; renvoie null si Python est absent.
    public static (int Exit, string Output)? RunPython(string code, string arg)
    {
        try
        {
            var psi = new ProcessStartInfo("python") { RedirectStandardOutput = true, RedirectStandardError = true, UseShellExecute = false };
            psi.ArgumentList.Add("-I");
            psi.ArgumentList.Add("-c");
            psi.ArgumentList.Add(code);
            psi.ArgumentList.Add(arg);
            psi.Environment["PYTHONUTF8"] = "1";
            using var p = Process.Start(psi)!;
            string output = p.StandardOutput.ReadToEnd() + p.StandardError.ReadToEnd();
            p.WaitForExit(30000);
            return (p.ExitCode, output);
        }
        catch (System.ComponentModel.Win32Exception)
        {
            return null;
        }
    }
}
