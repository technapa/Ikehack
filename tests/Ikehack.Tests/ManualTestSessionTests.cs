using Ikehack;
using Xunit;

namespace Ikehack.Tests;

/// Module de recette manuelle (Ikehack.exe --recette) : déroulé test par test et rapport.
public class ManualTestSessionTests
{
    private static ManualTestCase Case(string id) => new(id, "Test " + id, new[] { "faire " + id }, "attendu " + id);

    private static ManualTestSession ThreeCases() => new(new[] { Case("a"), Case("b"), Case("c") });

    [Fact]
    public void Catalog_covers_the_checks_the_automated_tests_cannot_do()
    {
        var ids = ManualTestCatalog.All.Select(c => c.Id).ToList();
        Assert.Equal(ids.Count, ids.Distinct().Count());
        foreach (string required in new[] { "voix", "notice", "export-dossier", "f12" })
            Assert.Contains(required, ids);
        Assert.All(ManualTestCatalog.All, c =>
        {
            Assert.False(string.IsNullOrWhiteSpace(c.Title));
            Assert.NotEmpty(c.Steps);
            Assert.False(string.IsNullOrWhiteSpace(c.Expected));
        });
    }

    [Fact]
    public void Walks_through_tests_one_by_one_then_finishes()
    {
        var s = ThreeCases();
        Assert.Equal(0, s.Index);
        s.Record(ManualTestOutcome.Passed, null);
        Assert.Equal(1, s.Index);
        s.Record(ManualTestOutcome.Failed, "  ne s'ouvre pas  ");
        s.Record(ManualTestOutcome.Skipped, "");
        Assert.True(s.IsFinished);
        Assert.Equal(1, s.Count(ManualTestOutcome.Passed));
        Assert.Equal(1, s.Count(ManualTestOutcome.Failed));
        Assert.Equal(1, s.Count(ManualTestOutcome.Skipped));
        Assert.Equal("ne s'ouvre pas", s.CommentOf(1));

        // Un clic de plus après la fin ne change rien.
        s.Record(ManualTestOutcome.Passed, null);
        Assert.Equal(ManualTestOutcome.Skipped, s.OutcomeOf(2));
    }

    [Fact]
    public void Previous_lets_you_change_an_answer()
    {
        var s = ThreeCases();
        s.Record(ManualTestOutcome.Failed, "x");
        s.Previous();
        Assert.Equal(0, s.Index);
        s.Record(ManualTestOutcome.Passed, null);
        Assert.Equal(ManualTestOutcome.Passed, s.OutcomeOf(0));

        s.Previous(); s.Previous();
        Assert.Equal(0, s.Index);

        s.Record(ManualTestOutcome.Passed, null);
        s.Record(ManualTestOutcome.Passed, null);
        s.Record(ManualTestOutcome.Passed, null);
        Assert.True(s.IsFinished);
        s.Previous();
        Assert.False(s.IsFinished);
        Assert.Equal(2, s.Index);
    }

    [Fact]
    public void Not_run_is_not_a_valid_answer()
    {
        Assert.Throws<ArgumentException>(() => ThreeCases().Record(ManualTestOutcome.NotRun, null));
    }

    [Fact]
    public void Report_lists_every_test_and_keeps_the_table_intact()
    {
        var s = ThreeCases();
        s.Record(ManualTestOutcome.Passed, null);
        s.Record(ManualTestOutcome.Failed, "colonne | cassée\nligne 2");
        string md = s.ToMarkdown(new DateTime(2026, 12, 10, 14, 30, 0), "1.0.0");

        Assert.Contains("- Date : 2026-12-10 14:30", md);
        Assert.Contains("- Version : 1.0.0", md);
        Assert.Contains("1 validé(s), 1 en échec, 0 passé(s), 1 non fait(s)", md);
        Assert.Contains("| 1 | Test a | Validé |  |", md);
        Assert.Contains("| 2 | Test b | Échec | colonne \\| cassée ligne 2 |", md);
        Assert.Contains("| 3 | Test c | Non fait |  |", md);

        var rows = md.Split('\n').Where(l => l.StartsWith("| ") && char.IsDigit(l[2])).ToList();
        Assert.Equal(3, rows.Count);
        Assert.All(rows, r => Assert.Equal(5, r.Replace("\\|", "").Count(ch => ch == '|')));
    }

    [Fact]
    public void Report_is_saved_as_a_markdown_file()
    {
        var s = ThreeCases();
        s.Record(ManualTestOutcome.Passed, null);
        string dir = TestHelpers.NewTempDir();
        string path = s.SaveReport(dir, new DateTime(2026, 12, 10, 14, 30, 5), "1.0.0");

        Assert.Equal(Path.Combine(dir, "recette-2026-12-10_143005.md"), path);
        Assert.StartsWith("# Recette manuelle Ikehack", File.ReadAllText(path));
    }
}
