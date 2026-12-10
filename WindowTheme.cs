using System.Runtime.InteropServices;
using System.Text.Json;
using System.Windows;
using System.Windows.Interop;
using System.Windows.Media;
using Color = System.Windows.Media.Color;
using ColorConverter = System.Windows.Media.ColorConverter;

namespace Ikehack
{
    /// <summary>
    /// Applique le thème clair / sombre de la page à la fenêtre Windows :
    /// barre de titre (DWM) et fond de la fenêtre, pour que tout passe en sombre ensemble.
    /// </summary>
    internal static class WindowTheme
    {
        internal const string LightBackground = "#EEF1F5";
        internal const string DarkBackground = "#16191E";

        // DWMWA_USE_IMMERSIVE_DARK_MODE : 20 (Windows 10 20H1+ / 11), 19 sur les versions antérieures.
        private const int DwmUseImmersiveDarkMode = 20;
        private const int DwmUseImmersiveDarkModeLegacy = 19;

        [DllImport("dwmapi.dll", PreserveSig = true)]
        private static extern int DwmSetWindowAttribute(IntPtr hwnd, int attribute, ref int value, int size);

        /// Lit le message {"action":"set_theme","dark":true|false} envoyé par la page.
        /// Renvoie null si le message est mal formé (le pont l'ignore alors).
        internal static bool? ParseSetTheme(JsonElement root)
        {
            if (root.ValueKind != JsonValueKind.Object) return null;
            if (!root.TryGetProperty("dark", out var dark)) return null;
            return dark.ValueKind switch
            {
                JsonValueKind.True => true,
                JsonValueKind.False => false,
                _ => null,
            };
        }

        internal static string BackgroundFor(bool dark) => dark ? DarkBackground : LightBackground;

        internal static void Apply(Window window, bool dark)
        {
            var color = (Color)ColorConverter.ConvertFromString(BackgroundFor(dark));
            window.Background = new SolidColorBrush(color);

            IntPtr hwnd = new WindowInteropHelper(window).Handle;
            if (hwnd == IntPtr.Zero) return;
            int value = dark ? 1 : 0;
            if (DwmSetWindowAttribute(hwnd, DwmUseImmersiveDarkMode, ref value, sizeof(int)) != 0)
                DwmSetWindowAttribute(hwnd, DwmUseImmersiveDarkModeLegacy, ref value, sizeof(int));
        }
    }
}
