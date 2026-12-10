using System.IO;

namespace Ikehack
{
    /// <summary>
    /// Contrôles de sécurité du pont WebView2 (audit 2026-12-09 : S-03, S-04, S-06, S-07),
    /// regroupés ici pour être couverts par les tests de régression.
    /// </summary>
    internal static class SecurityGuards
    {
        internal const string AppHost = "ikehack.local";
        internal const string AppOrigin = "https://" + AppHost + "/";

        internal const double MinScale = 0.01, MaxScale = 1.0;
        internal const int MaxPlanElements = 20000;
        internal const double MaxPartSizeMm = 20000;

#if DEBUG
        internal const bool DevToolsEnabled = true;
#else
        internal const bool DevToolsEnabled = false;
#endif

        // S-03 : seule la page de l'appli peut parler au pont et être affichée.
        internal static bool IsAppUri(string? uri) =>
            uri != null && uri.StartsWith(AppOrigin, StringComparison.OrdinalIgnoreCase);

        // S-04 : « Afficher dans le dossier » n'accepte que le dernier fichier exporté par l'appli.
        internal static bool IsAllowedRevealPath(string? targetPath, string? lastExportPath)
        {
            if (string.IsNullOrWhiteSpace(targetPath) || lastExportPath == null) return false;
            try
            {
                return string.Equals(Path.GetFullPath(targetPath), lastExportPath, StringComparison.OrdinalIgnoreCase);
            }
            catch (Exception)
            {
                return false;
            }
        }

        // S-07 : revérifie côté C# ce que les curseurs de la page garantissent déjà
        // (évite un gel de l'appli ou un fichier géant).
        internal static string? CheckPlanLimits(PlanData plan, double scale)
        {
            if (double.IsNaN(scale) || scale < MinScale || scale > MaxScale)
                return "Échelle d'export hors limites.";
            if (plan.Parts.Count + plan.Hardware.Count + plan.Items.Count > MaxPlanElements)
                return "Modèle trop complexe pour être exporté.";
            foreach (var p in plan.Parts)
            {
                foreach (double v in p.Size)
                    if (double.IsNaN(v) || double.IsInfinity(v) || Math.Abs(v) > MaxPartSizeMm)
                        return "Dimensions de pièce hors limites.";
                if (p.Qty < 0 || p.Qty > MaxPlanElements)
                    return "Quantité de pièces hors limites.";
            }
            return null;
        }
    }
}
