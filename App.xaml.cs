using System;
using System.IO;
using System.Windows;

namespace Ikehack
{
    public partial class App : System.Windows.Application
    {
        public static string? SmokeTestScreenshotPath { get; private set; }
        internal static string? WorkshopTestDirectory { get; private set; }

        protected override void OnStartup(StartupEventArgs e)
        {
            base.OnStartup(e);

            if (e.Args.Length == 2 && e.Args[0] == "--test-workshop")
            {
                var target = Path.GetFullPath(e.Args[1]);
                if (Directory.Exists(target) || File.Exists(target)) { Environment.Exit(3); return; }
                WorkshopTestDirectory = Directory.CreateDirectory(target).FullName;
            }

            if (e.Args.Length > 0 && e.Args[0] == "--test-export")
            {
                try
                {
                    string outDir = e.Args.Length > 1 ? e.Args[1] : Path.Combine(AppDomain.CurrentDomain.BaseDirectory, "TestExports");
                    Directory.CreateDirectory(outDir);
                    CadExporter.RunSelfTest(outDir);
                    Environment.Exit(0);
                }
                catch (Exception ex)
                {
                    Console.Error.WriteLine(ex.ToString());
                    Environment.Exit(1);
                }
                return;
            }

            if (e.Args.Length > 0 && e.Args[0] == "--smoke-test")
            {
                SmokeTestScreenshotPath = e.Args.Length > 1
                    ? e.Args[1]
                    : Path.Combine(@"C:\App\Ikehack\Exports", "smoke_ui.png");
            }

            var mainWindow = new MainWindow();
            mainWindow.Show();

            // Recette manuelle : fenêtre flottante qui guide les tests un par un.
            if (e.Args.Length > 0 && e.Args[0] == "--recette")
            {
                var recette = new RecetteWindow { Owner = mainWindow };
                recette.Show();
            }
        }
    }
}
