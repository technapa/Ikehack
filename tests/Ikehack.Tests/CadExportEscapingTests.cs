using Ikehack;
using Xunit;

namespace Ikehack.Tests;

/// Audit S-02 (injection dans le script Fusion 360) et bogue de l'apostrophe dans l'en-tête STEP.
public class CadExportEscapingTests
{
    private const string Payload = "X\\'\n__import__('os').system('calc')\n#";

    [Theory]
    [InlineData("abc", "abc")]
    [InlineData("l'etagere", "l\\'etagere")]
    [InlineData("a\\b", "a\\\\b")]
    [InlineData("a\nb\rc\td", "a b c d")]
    [InlineData(null, "")]
    public void PyStr_escapes_backslash_quote_and_line_breaks(string? input, string expected)
    {
        Assert.Equal(expected, CadExporter.PyStr(input));
    }

    [Fact]
    public void OneLine_replaces_unicode_line_separators()
    {
        string input = "a" + (char)0x2028 + "b" + (char)0x2029 + "c";
        Assert.Equal("a b c", CadExporter.OneLine(input));
    }

    [Fact]
    public void PyStr_never_leaves_an_unescaped_quote()
    {
        string escaped = CadExporter.PyStr(Payload);
        Assert.DoesNotContain('\n', escaped);
        for (int i = 0; i < escaped.Length; i++)
        {
            if (escaped[i] != '\'') continue;
            int backslashes = 0;
            for (int j = i - 1; j >= 0 && escaped[j] == '\\'; j--) backslashes++;
            Assert.True(backslashes % 2 == 1, $"apostrophe non échappée en position {i} : {escaped}");
        }
    }

    [Theory]
    [InlineData("l'etagere.step", "l''etagere.step")]
    [InlineData("a\nb", "a b")]
    public void StepStr_doubles_quotes_and_removes_line_breaks(string input, string expected)
    {
        Assert.Equal(expected, CadExporter.StepStr(input));
    }

    [Fact]
    public void Fusion_script_with_trapped_name_contains_no_injected_code()
    {
        string dir = TestHelpers.NewTempDir();
        string path = Path.Combine(dir, "trap_fusion360.py");
        CadExporter.WriteFusion360PythonScript(path, TestHelpers.SamplePlan(Payload, Payload), TestHelpers.Options());

        string[] lines = File.ReadAllLines(path);
        Assert.DoesNotContain(lines, l => l.TrimStart().StartsWith("__import__", StringComparison.Ordinal));

        // Contrôle fort : l'arbre syntaxique Python ne doit contenir aucun appel à system().
        const string check =
            "import ast,sys\n" +
            "t=ast.parse(open(sys.argv[1],encoding='utf-8').read())\n" +
            "bad=[n for n in ast.walk(t) if isinstance(n,ast.Call) and getattr(n.func,'attr',None)=='system']\n" +
            "print('BAD' if bad else 'OK')\n" +
            "sys.exit(1 if bad else 0)\n";
        var result = TestHelpers.RunPython(check, path);
        if (result is { } r)
            Assert.True(r.Exit == 0, "Script Fusion 360 invalide ou piégé : " + r.Output);
    }

    [Fact]
    public void Step_header_escapes_apostrophe_in_file_name()
    {
        string dir = TestHelpers.NewTempDir();
        string path = Path.Combine(dir, "l'etagere.step");
        CadExporter.WriteStepAp214(path, TestHelpers.SamplePlan(), TestHelpers.Options());

        string text = File.ReadAllText(path);
        Assert.Contains("FILE_NAME('l''etagere.step',", text);
    }

    [Fact]
    public void Obj_comment_keeps_trapped_name_on_one_line()
    {
        string dir = TestHelpers.NewTempDir();
        string path = Path.Combine(dir, "trap.obj");
        CadExporter.WriteObjAndMtl(path, TestHelpers.SamplePlan("A\nINJECTED_NAME", "B\rINJECTED_VARIANT"), TestHelpers.Options());

        string[] lines = File.ReadAllLines(path);
        Assert.DoesNotContain(lines, l => l.StartsWith("INJECTED", StringComparison.Ordinal));
        Assert.Contains(lines, l => l.StartsWith("# ", StringComparison.Ordinal) && l.Contains("INJECTED_NAME") && l.Contains("INJECTED_VARIANT"));
    }

    [Fact]
    public void Obj_object_names_from_trapped_part_names_are_sanitized()
    {
        var plan = TestHelpers.SamplePlan();
        plan.Parts[0].Name = "Side\nv 9 9 9";
        plan.Parts[0].Label = "A\nf 9 9 9";
        string dir = TestHelpers.NewTempDir();
        string path = Path.Combine(dir, "trap_parts.obj");
        CadExporter.WriteObjAndMtl(path, plan, TestHelpers.Options());

        foreach (string l in File.ReadAllLines(path).Where(l => l.StartsWith("o ", StringComparison.Ordinal)))
            Assert.Matches("^o [A-Za-z0-9_]+$", l);
        Assert.DoesNotContain(File.ReadAllLines(path), l => l == "v 9 9 9" || l == "f 9 9 9");
    }

    [Fact]
    public void Self_test_still_produces_all_export_files()
    {
        string dir = TestHelpers.NewTempDir();
        CadExporter.RunSelfTest(dir);
        foreach (string f in new[] { "kallax-2x2.stl", "kallax-2x2.step", "kallax-2x2_fusion360.py", "kallax-2x2.obj", "kallax-2x2_pack.zip" })
        {
            var info = new FileInfo(Path.Combine(dir, f));
            Assert.True(info.Exists && info.Length > 0, f + " manquant ou vide");
        }
    }
}
