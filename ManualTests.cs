using System.Globalization;
using System.IO;
using System.Text;

namespace Ikehack
{
    internal enum ManualTestOutcome { NotRun, Passed, Failed, Skipped }

    internal sealed record ManualTestCase(string Id, string Title, string[] Steps, string Expected);

    /// <summary>Liste des vérifications à faire à la main (ce que les tests automatiques ne couvrent pas).</summary>
    internal static class ManualTestCatalog
    {
        internal static IReadOnlyList<ManualTestCase> All { get; } = new[]
        {
            new ManualTestCase("demarrage", "Démarrage de l'appli",
                new[] { "Regarder la fenêtre principale qui vient de s'ouvrir." },
                "Le titre affiche « Ikehack », le meuble KALLAX 2 × 2 apparaît en 3D avec ses cotes, aucun message d'erreur."),

            new ManualTestCase("voix", "Voix française",
                new[] { "Vérifier que le son de l'ordinateur est allumé.", "Cliquer sur « Notice Pas-à-Pas » (« Notice » sur écran moyen), puis sur « Voix FR » (« Voix » sur écran moyen) dans la barre d'outils." },
                "L'étape affichée en bas de l'écran est en français, et une voix française naturelle (voix neuronale « siwis », pas la voix robotique de Windows) la lit en une à deux secondes."),

            new ManualTestCase("notice", "Notice animée pas à pas",
                new[] { "Cliquer sur « Notice Pas-à-Pas ».", "Cliquer trois fois sur « Suivant ».", "Cliquer sur « Pause », puis sur « Reprendre »." },
                "Chaque étape s'anime (pièce qui glisse, flèche), le numéro d'étape avance, Pause arrête l'animation et Reprendre la relance."),

            new ManualTestCase("eclate", "Vue éclatée et thème sombre",
                new[] { "Cliquer sur « Éclaté & Pièces » (« Éclaté » sur écran moyen).", "Cliquer sur « Thème Sombre », puis sur « Thème Clair »." },
                "Les panneaux s'étalent à plat avec leurs repères (A, B, C…) ; l'interface passe en sombre puis revient en clair sans défaut d'affichage."),

            new ManualTestCase("recherche", "Recherche rapide par nom",
                new[] { "Taper BILLY 80x202 dans le champ de recherche en haut, puis appuyer sur Entrée.", "Coller le lien https://www.ikea.com/fr/fr/p/kallax-etagere-blanc-80275887/ à la place, puis cliquer sur « Charger »." },
                "BILLY 80 × 202 cm se charge dans la vue 3D et le catalogue est filtré ; avec le lien IKEA, une étagère KALLAX s'ouvre."),

            new ManualTestCase("export-dossier", "Export rapide et « Afficher dans le dossier »",
                new[] { "Ouvrir l'onglet « Export STL / Fusion » à droite.", "Cliquer sur « Export Rapide » de la carte STL.", "Dans la barre d'état en bas, cliquer sur « Afficher dans le dossier »." },
                "L'Explorateur Windows s'ouvre sur C:\\App\\Ikehack\\Exports avec le fichier .stl sélectionné."),

            new ManualTestCase("enregistrer-sous", "Enregistrer sous… (STEP)",
                new[] { "Cliquer sur « Enregistrer .STEP… ».", "Choisir le Bureau comme dossier et valider." },
                "Une boîte d'enregistrement Windows s'ouvre, le fichier .step est créé sur le Bureau et un message confirme l'export."),

            new ManualTestCase("dossier-exports", "Bouton « Dossier Exports »",
                new[] { "Cliquer sur « Dossier Exports » en haut à droite." },
                "L'Explorateur Windows s'ouvre sur C:\\App\\Ikehack\\Exports."),

            new ManualTestCase("f12", "Outils de développement désactivés",
                new[] { "Cliquer dans la vue 3D.", "Appuyer sur F12, puis sur Ctrl+Maj+I.", "Faire un clic droit dans la page." },
                "Rien ne s'ouvre : ni outils de développement, ni menu contextuel du navigateur."),

            new ManualTestCase("fusion", "Script Fusion 360 (si Fusion 360 est installé)",
                new[] { "Faire un « Export Rapide » de la carte Script Fusion 360.", "Dans Fusion 360 : Utilitaires → Scripts et compléments → + → choisir le .py exporté → Exécuter." },
                "Fusion 360 reconstruit le meuble avec ses composants et ses paramètres. Sans Fusion 360, cliquer sur « Passer »."),
        };
    }

    /// <summary>Déroulé d'une recette : test courant, résultats et rapport.</summary>
    internal sealed class ManualTestSession
    {
        private readonly ManualTestOutcome[] _outcomes;
        private readonly string[] _comments;

        internal ManualTestSession(IReadOnlyList<ManualTestCase> cases)
        {
            if (cases.Count == 0) throw new ArgumentException("Aucun test.", nameof(cases));
            Cases = cases;
            _outcomes = new ManualTestOutcome[cases.Count];
            _comments = new string[cases.Count];
            Array.Fill(_comments, "");
        }

        internal IReadOnlyList<ManualTestCase> Cases { get; }
        internal int Index { get; private set; }
        internal ManualTestCase Current => Cases[Index];
        internal bool IsFinished { get; private set; }

        internal ManualTestOutcome OutcomeOf(int i) => _outcomes[i];
        internal string CommentOf(int i) => _comments[i];
        internal int Count(ManualTestOutcome o) => _outcomes.Count(x => x == o);

        /// Enregistre le résultat du test courant puis passe au suivant (ou termine).
        internal void Record(ManualTestOutcome outcome, string? comment)
        {
            if (outcome == ManualTestOutcome.NotRun) throw new ArgumentException("Résultat attendu.", nameof(outcome));
            if (IsFinished) return;
            _outcomes[Index] = outcome;
            _comments[Index] = (comment ?? "").Trim();
            if (Index < Cases.Count - 1) Index++;
            else IsFinished = true;
        }

        internal void Previous()
        {
            if (IsFinished) { IsFinished = false; return; }
            if (Index > 0) Index--;
        }

        internal string ToMarkdown(DateTime when, string version)
        {
            var sb = new StringBuilder();
            sb.AppendLine("# Recette manuelle Ikehack");
            sb.AppendLine();
            sb.AppendLine($"- Date : {when.ToString("yyyy-MM-dd HH:mm", CultureInfo.InvariantCulture)}");
            sb.AppendLine($"- Version : {Cell(version)}");
            sb.AppendLine($"- Résultat : {Count(ManualTestOutcome.Passed)} validé(s), {Count(ManualTestOutcome.Failed)} en échec, "
                          + $"{Count(ManualTestOutcome.Skipped)} passé(s), {Count(ManualTestOutcome.NotRun)} non fait(s)");
            sb.AppendLine();
            sb.AppendLine("| # | Test | Résultat | Commentaire |");
            sb.AppendLine("|---|---|---|---|");
            for (int i = 0; i < Cases.Count; i++)
                sb.AppendLine($"| {i + 1} | {Cell(Cases[i].Title)} | {Label(_outcomes[i])} | {Cell(_comments[i])} |");
            return sb.ToString();
        }

        internal string SaveReport(string directory, DateTime when, string version)
        {
            Directory.CreateDirectory(directory);
            string path = Path.Combine(directory, $"recette-{when.ToString("yyyy-MM-dd_HHmmss", CultureInfo.InvariantCulture)}.md");
            File.WriteAllText(path, ToMarkdown(when, version), new UTF8Encoding(false));
            return path;
        }

        internal static string Label(ManualTestOutcome o) => o switch
        {
            ManualTestOutcome.Passed => "Validé",
            ManualTestOutcome.Failed => "Échec",
            ManualTestOutcome.Skipped => "Passé",
            _ => "Non fait",
        };

        // Une cellule de tableau Markdown tient sur une ligne et ne casse pas les colonnes.
        internal static string Cell(string? s) =>
            CadExporter.OneLine(s).Replace("\\", "\\\\").Replace("|", "\\|").Trim();
    }
}
