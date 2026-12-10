using System.Diagnostics;
using System.IO;
using System.Reflection;
using System.Windows;
using System.Windows.Media;
using Color = System.Windows.Media.Color;
using MessageBox = System.Windows.MessageBox;

namespace Ikehack
{
    /// <summary>
    /// Fenêtre flottante de recette manuelle (Ikehack.exe --recette) : présente chaque test
    /// manuel, l'un après l'autre, avec Valider / Échec / Passer, puis enregistre un rapport.
    /// </summary>
    public partial class RecetteWindow : Window
    {
        internal const string ReportDirectory = @"C:\App\Ikehack\Recette";

        private readonly ManualTestSession _session = new(ManualTestCatalog.All);
        private string? _reportPath;

        public RecetteWindow()
        {
            InitializeComponent();
            Progress.Maximum = _session.Cases.Count;
            Loaded += (_, _) =>
            {
                // En haut à droite de l'écran, pour laisser la fenêtre principale visible.
                var area = SystemParameters.WorkArea;
                Left = area.Right - ActualWidth - 16;
                Top = area.Top + 16;
            };
            Refresh();
        }

        private void Refresh()
        {
            int total = _session.Cases.Count;
            int done = total - _session.Count(ManualTestOutcome.NotRun);
            Progress.Value = done;

            if (_session.IsFinished)
            {
                ShowSummary();
                return;
            }

            TestPanel.Visibility = Visibility.Visible;
            DonePanel.Visibility = Visibility.Collapsed;

            var test = _session.Current;
            ProgressText.Text = $"Test {_session.Index + 1} / {total}";
            TestTitle.Text = test.Title;
            var previous = _session.OutcomeOf(_session.Index);
            TestStatus.Text = previous == ManualTestOutcome.NotRun ? "" : "Déjà noté : " + ManualTestSession.Label(previous);
            StepsList.ItemsSource = test.Steps.Select((s, i) => $"{i + 1}. {s}").ToList();
            TestExpected.Text = test.Expected;
            CommentBox.Text = _session.CommentOf(_session.Index);
            PreviousButton.IsEnabled = _session.Index > 0;
            CommentBox.Focus();
        }

        private void ShowSummary()
        {
            TestPanel.Visibility = Visibility.Collapsed;
            DonePanel.Visibility = Visibility.Visible;
            ProgressText.Text = "Terminé";

            int failed = _session.Count(ManualTestOutcome.Failed);
            SummaryText.Text =
                $"{_session.Count(ManualTestOutcome.Passed)} validé(s), {failed} en échec, {_session.Count(ManualTestOutcome.Skipped)} passé(s)."
                + (failed > 0 ? " Les commentaires des échecs sont dans le rapport." : "");

            ResultsList.ItemsSource = _session.Cases.Select((c, i) => new
            {
                c.Title,
                Label = ManualTestSession.Label(_session.OutcomeOf(i)),
                Color = new SolidColorBrush(_session.OutcomeOf(i) switch
                {
                    ManualTestOutcome.Passed => Color.FromRgb(0x19, 0x80, 0x38),
                    ManualTestOutcome.Failed => Color.FromRgb(0xDA, 0x1E, 0x28),
                    _ => Color.FromRgb(0x5C, 0x68, 0x78),
                }),
            }).ToList();

            try
            {
                string version = Assembly.GetExecutingAssembly().GetName().Version?.ToString(3) ?? "?";
                _reportPath = _session.SaveReport(ReportDirectory, DateTime.Now, version);
                ReportPathText.Text = "Rapport enregistré : " + _reportPath;
            }
            catch (Exception ex) when (ex is IOException || ex is UnauthorizedAccessException)
            {
                _reportPath = null;
                ReportPathText.Text = "Le rapport n'a pas pu être enregistré : " + ex.Message;
            }
        }

        private void Record(ManualTestOutcome outcome)
        {
            _session.Record(outcome, CommentBox.Text);
            Refresh();
        }

        private void Pass_Click(object sender, RoutedEventArgs e) => Record(ManualTestOutcome.Passed);
        private void Skip_Click(object sender, RoutedEventArgs e) => Record(ManualTestOutcome.Skipped);

        private void Fail_Click(object sender, RoutedEventArgs e)
        {
            if (string.IsNullOrWhiteSpace(CommentBox.Text))
            {
                var answer = MessageBox.Show(this,
                    "Décrire en quelques mots ce qui ne va pas aidera à corriger. Noter l'échec sans commentaire ?",
                    "Recette manuelle", MessageBoxButton.YesNo, MessageBoxImage.Question, MessageBoxResult.No);
                if (answer != MessageBoxResult.Yes) { CommentBox.Focus(); return; }
            }
            Record(ManualTestOutcome.Failed);
        }

        private void Previous_Click(object sender, RoutedEventArgs e)
        {
            _session.Previous();
            Refresh();
        }

        private void OpenReport_Click(object sender, RoutedEventArgs e)
        {
            if (_reportPath == null || !File.Exists(_reportPath)) return;
            Process.Start(new ProcessStartInfo
            {
                FileName = "explorer.exe",
                Arguments = $"/select,\"{_reportPath}\"",
                UseShellExecute = true,
            });
        }

        private void Close_Click(object sender, RoutedEventArgs e) => Close();
    }
}
