using System;
using System.Diagnostics;
using System.Globalization;
using System.IO;
using System.Text;
using System.Text.Json;
using System.Windows;
using Microsoft.Web.WebView2.Core;
using SaveFileDialog = Microsoft.Win32.SaveFileDialog;
using MessageBox = System.Windows.MessageBox;

namespace Ikehack
{
    public partial class MainWindow : Window
    {
        private readonly string _defaultExportsDir = @"C:\App\Ikehack\Exports";
        private readonly NeuralVoice _voice = new(
            Path.Combine(AppContext.BaseDirectory, "Voice"),
            Path.Combine(Path.GetTempPath(), "Ikehack-voix"));

        // Dernier fichier réellement écrit par l'appli : seul chemin accepté par « open_file_location ».
        private string? _lastExportPath;

        private static bool IsAppUri(string? uri) => SecurityGuards.IsAppUri(uri);

        public MainWindow()
        {
            InitializeComponent();
            Loaded += MainWindow_Loaded;
            Closed += (_, _) => _voice.Dispose();
        }

        private async void MainWindow_Loaded(object sender, RoutedEventArgs e)
        {
            try
            {
                Directory.CreateDirectory(_defaultExportsDir);

                string userDataFolder = Path.Combine(
                    Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),
                    "Ikehack",
                    "WebView2"
                );
                // Les essais de l’atelier ne doivent jamais lire ou modifier le vrai brouillon.
                if (App.WorkshopTestDirectory is string target)
                    userDataFolder = Path.Combine(target, "ProfilTest");
                Directory.CreateDirectory(userDataFolder);

                var env = await CoreWebView2Environment.CreateAsync(null, userDataFolder);
                await WebView.EnsureCoreWebView2Async(env);

                WebView.CoreWebView2.Settings.AreDefaultContextMenusEnabled = false;
                WebView.CoreWebView2.Settings.IsStatusBarEnabled = false;
                WebView.CoreWebView2.Settings.AreDevToolsEnabled = SecurityGuards.DevToolsEnabled;

                string assetsDir = Path.Combine(AppDomain.CurrentDomain.BaseDirectory, "Assets");
                if (!Directory.Exists(assetsDir))
                {
                    assetsDir = Path.Combine(Directory.GetCurrentDirectory(), "Assets");
                }

                WebView.CoreWebView2.SetVirtualHostNameToFolderMapping(
                    SecurityGuards.AppHost,
                    assetsDir,
                    CoreWebView2HostResourceAccessKind.Allow
                );

                // La WebView ne quitte jamais la page locale de l'appli.
                WebView.CoreWebView2.NavigationStarting += (s, a) => { if (!IsAppUri(a.Uri)) a.Cancel = true; };
                WebView.CoreWebView2.FrameNavigationStarting += (s, a) => { if (!IsAppUri(a.Uri)) a.Cancel = true; };
                WebView.CoreWebView2.NewWindowRequested += (s, a) => a.Handled = true;

                WebView.CoreWebView2.WebMessageReceived += CoreWebView2_WebMessageReceived;
                WebView.CoreWebView2.NavigationCompleted += CoreWebView2_NavigationCompleted;
                WebView.CoreWebView2.Navigate(SecurityGuards.AppOrigin + "index.html");
            }
            catch (Exception ex)
            {
                MessageBox.Show(
                    "Erreur lors de l'initialisation du moteur graphique 3D WebView2 :\n" + ex.Message,
                    "Ikehack — Erreur d'initialisation",
                    MessageBoxButton.OK,
                    MessageBoxImage.Error
                );
            }
        }

        private async void CoreWebView2_NavigationCompleted(object? sender, CoreWebView2NavigationCompletedEventArgs e)
        {
            if (App.WorkshopTestDirectory is string target)
            {
                try
                {
                    if (!e.IsSuccess) throw new IOException("Chargement de l’atelier impossible.");
                    var cleared = await WebView.CoreWebView2.ExecuteScriptAsync("""
                        (() => {
                            const click = id => document.getElementById(id).click();
                            const key = "ikehack.atelier.v1";
                            click("open-workshop");
                            const field = document.getElementById("wk-name");
                            field.value = "Essai de confidentialité";
                            field.dispatchEvent(new Event("change", {bubbles:true}));
                            const draft = localStorage.getItem(key);
                            if (JSON.parse(draft).name !== field.value) return false;
                            click("wk-clear"); click("wk-cancel");
                            if (localStorage.getItem(key) !== draft) return false;
                            click("wk-clear"); click("wk-erase"); click("wk-back"); click("wk-next");
                            document.getElementById("workshop").close();
                            return localStorage.getItem(key) === null && field.value !== "Essai de confidentialité";
                        })()
                        """);
                    if (cleared != "true") throw new InvalidDataException("Effacement du brouillon incorrect.");
                    var json = await WebView.CoreWebView2.ExecuteScriptAsync("window.workshopExample()");
                    using var doc = JsonDocument.Parse(json);
                    var root = doc.RootElement;
                    var file = Path.Combine(target, "Bibliotheque.ikehack");
                    File.WriteAllText(file, root.GetProperty("project").GetRawText());
                    WorkshopFiles.ReadProject(file);
                    var plan = CadExporter.ParsePlanJson(root.GetProperty("plan").GetRawText());
                    if (SecurityGuards.CheckPlanLimits(plan, 1) != null || plan.Items.Count != 34)
                        throw new InvalidDataException("Assemblage inattendu.");
                    WorkshopFiles.WriteCutPack(Path.Combine(target,"Decoupe.zip"),root.GetProperty("sheets"),root.GetProperty("bores"));
                    WorkshopFiles.WriteFusion(Path.Combine(target,"Bibliotheque.py"),root.GetProperty("plan"));
                    WorkshopFiles.Write3mf(Path.Combine(target,"Bibliotheque.3mf"),plan);
                    CadExporter.WriteStepAp214(Path.Combine(target,"Bibliotheque.step"),plan,new ExportOptions());
                    await PrintWorkshop(Path.Combine(target,"Bibliotheque.pdf"));
                    Environment.Exit(0);
                }
                catch (Exception ex)
                {
                    File.WriteAllText(Path.Combine(target,"erreur.txt"), ex.ToString());
                    Environment.Exit(2);
                }
                return;
            }
            if (string.IsNullOrWhiteSpace(App.SmokeTestScreenshotPath))
                return;

            try
            {
                await System.Threading.Tasks.Task.Delay(1800);
                // Déclencher les exports rapides depuis le vrai moteur JS Bygga
                await WebView.CoreWebView2.ExecuteScriptAsync(@"
                    (function() {
                        var b1 = document.getElementById('btn-quick-stl');
                        var b2 = document.getElementById('btn-quick-step');
                        var b3 = document.getElementById('btn-quick-fusion-py');
                        if (b1) b1.click();
                        if (b2) b2.click();
                        if (b3) b3.click();
                    })();
                ");
                await System.Threading.Tasks.Task.Delay(800);

                string dir = Path.GetDirectoryName(App.SmokeTestScreenshotPath) ?? _defaultExportsDir;
                Directory.CreateDirectory(dir);
                using (var fs = new FileStream(App.SmokeTestScreenshotPath, FileMode.Create, FileAccess.Write))
                {
                    await WebView.CoreWebView2.CapturePreviewAsync(CoreWebView2CapturePreviewImageFormat.Png, fs);
                }
                Environment.Exit(0);
            }
            catch (Exception ex)
            {
                File.WriteAllText(App.SmokeTestScreenshotPath + ".err.txt", ex.ToString());
                Environment.Exit(2);
            }
        }

        private void CoreWebView2_WebMessageReceived(object? sender, CoreWebView2WebMessageReceivedEventArgs e)
        {
            if (!IsAppUri(e.Source)) return;

            try
            {
                string json = e.WebMessageAsJson;
                using var doc = JsonDocument.Parse(json);
                var root = doc.RootElement;

                string action = root.TryGetProperty("action", out var actProp) ? (actProp.GetString() ?? "") : "";
                switch (action)
                {
                    case "work_fusion":
                    case "work_open":
                    case "work_save":
                    case "work_pdf":
                    case "work_dxf":
                    case "export_3mf":
                        WorkshopCommand(action, root.Clone());
                        break;
                    case "export_stl":
                        HandleExport(root, "stl");
                        break;
                    case "export_step":
                        HandleExport(root, "step");
                        break;
                    case "export_fusion_py":
                        HandleExport(root, "fusion_py");
                        break;
                    case "export_obj":
                        HandleExport(root, "obj");
                        break;
                    case "export_pack_zip":
                        HandleExport(root, "pack_zip");
                        break;
                    case "export_bom_csv":
                        HandleExportBomCsv(root);
                        break;
                    case "open_file_location":
                        if (root.TryGetProperty("path", out var pathProp))
                        {
                            string? targetPath = pathProp.GetString();
                            if (SecurityGuards.IsAllowedRevealPath(targetPath, _lastExportPath)
                                && File.Exists(targetPath))
                            {
                                Process.Start(new ProcessStartInfo
                                {
                                    FileName = "explorer.exe",
                                    Arguments = $"/select,\"{targetPath}\"",
                                    UseShellExecute = true
                                });
                            }
                        }
                        break;
                    case "speak":
                        HandleSpeak(root);
                        break;
                    case "stop_speaking":
                        _voice.Stop();
                        break;
                    case "set_theme":
                        if (WindowTheme.ParseSetTheme(root) is bool dark)
                        {
                            WindowTheme.Apply(this, dark);
                            WebView.DefaultBackgroundColor = dark
                                ? System.Drawing.Color.FromArgb(0x16, 0x19, 0x1E)
                                : System.Drawing.Color.FromArgb(0xEE, 0xF1, 0xF5);
                        }
                        break;
                    case "open_exports_folder":
                        Directory.CreateDirectory(_defaultExportsDir);
                        Process.Start(new ProcessStartInfo
                        {
                            FileName = "explorer.exe",
                            Arguments = $"\"{_defaultExportsDir}\"",
                            UseShellExecute = true
                        });
                        break;
                }
            }
            catch (Exception ex)
            {
                SendToast("error", "Erreur d'exécution : " + ex.Message, null);
            }
        }

        private async System.Threading.Tasks.Task PrintWorkshop(string path)
        {
            var settings = WebView.CoreWebView2.Environment.CreatePrintSettings();
            settings.ShouldPrintBackgrounds = true;
            settings.ShouldPrintHeaderAndFooter = false;
            settings.PageWidth = 210 / 25.4;
            settings.PageHeight = 297 / 25.4;
            if (!await WebView.CoreWebView2.PrintToPdfAsync(path, settings))
                throw new IOException("Impression PDF impossible.");
        }

        private async void WorkshopCommand(string action, JsonElement message)
        {
            try
            {
                if (action == "work_open")
                {
                    var open = new Microsoft.Win32.OpenFileDialog { Filter = "Projet Ikehack|*.ikehack" };
                    if (open.ShowDialog(this) != true) return;
                    var project = WorkshopFiles.ReadProject(open.FileName);
                    WebView.CoreWebView2.PostWebMessageAsJson(JsonSerializer.Serialize(new { type = "work_open", project, requestId = message.GetProperty("requestId").GetInt32() }));
                    return;
                }
                var (ext, title) = action switch
                {
                    "work_fusion" => ("py", "Script paramétrique Fusion 360"),
                    "work_save" => ("ikehack", "Projet Ikehack"),
                    "work_pdf" => ("pdf", "Dossier de fabrication"),
                    "work_dxf" => ("zip", "Plans DXF et débit CSV"),
                    "export_3mf" => ("3mf", "Assemblage 3MF"),
                    _ => throw new InvalidOperationException()
                };
                var save = new SaveFileDialog { Title = title, Filter = $"{title}|*.{ext}", DefaultExt = "." + ext,
                    InitialDirectory = _defaultExportsDir, FileName = "Atelier." + ext, OverwritePrompt = true };
                if (save.ShowDialog(this) != true) return;
                if (!Path.GetExtension(save.FileName).Equals("." + ext, StringComparison.OrdinalIgnoreCase))
                    throw new InvalidDataException("Extension attendue : ." + ext);
                string tmp = Path.Combine(Path.GetDirectoryName(save.FileName)!, $"{Guid.NewGuid():N}.{ext}");
                try
                {
                    switch (action)
                    {
                        case "work_save":
                            string data = message.GetProperty("project").GetRawText();
                            if (Encoding.UTF8.GetByteCount(data) > WorkshopFiles.ProjectLimit)
                                throw new InvalidDataException("Projet trop volumineux.");
                            File.WriteAllText(tmp, data);
                            break;
                        case "work_pdf":
                            await PrintWorkshop(tmp);
                            break;
                        case "work_fusion":
                            WorkshopFiles.WriteFusion(tmp, message.GetProperty("plan"));
                            break;
                        case "work_dxf":
                            await System.Threading.Tasks.Task.Run(() => WorkshopFiles.WriteCutPack(tmp, message.GetProperty("sheets"), message.GetProperty("bores")));
                            break;
                        case "export_3mf":
                            var plan = CadExporter.ParsePlanJson(message.GetProperty("plan").GetRawText());
                            if (SecurityGuards.CheckPlanLimits(plan, 1) is string error)
                                throw new InvalidDataException(error);
                            if (plan.Items.Count > 600 || plan.Parts.Any(p => p.Shape != "box" || p.Pieces.Count != 0))
                                throw new InvalidDataException("Le 3MF de l’atelier accepte uniquement les panneaux.");
                            await System.Threading.Tasks.Task.Run(() => WorkshopFiles.Write3mf(tmp, plan));
                            break;
                    }
                    File.Move(tmp, save.FileName, true);
                }
                finally { if (File.Exists(tmp)) File.Delete(tmp); }
                SendToast("success", "Enregistré dans " + save.FileName, save.FileName);
            }
            catch (Exception ex) { if (IsLoaded) SendToast("error", ex.Message, null); }
        }

        private void HandleExport(JsonElement root, string format)
        {
            if (!root.TryGetProperty("plan", out var planElement))
            {
                SendToast("error", "Aucun plan 3D actif à exporter.", null);
                return;
            }

            string planJson = planElement.GetRawText();
            var plan = CadExporter.ParsePlanJson(planJson);

            var options = new ExportOptions
            {
                Scale = root.TryGetProperty("scaleFactor", out var sf) && sf.ValueKind == JsonValueKind.Number ? sf.GetDouble() : 1.0,
                IncludeHoles = !root.TryGetProperty("includeHoles", out var ih) || ih.ValueKind != JsonValueKind.False,
                IncludeHardware = root.TryGetProperty("includeHardware", out var ihw) && ihw.ValueKind == JsonValueKind.True,
                ZUpOrientation = !root.TryGetProperty("zUp", out var zup) || zup.ValueKind != JsonValueKind.False,
                OnlyPartRef = root.TryGetProperty("onlyPartId", out var op) && op.ValueKind == JsonValueKind.String ? op.GetString() : null
            };

            string? limitError = SecurityGuards.CheckPlanLimits(plan, options.Scale);
            if (limitError != null)
            {
                SendToast("error", limitError, null);
                return;
            }

            bool quickExport = root.TryGetProperty("quick", out var qProp) && qProp.ValueKind == JsonValueKind.True;

            string safeSlug = SanitizeFileName(string.IsNullOrWhiteSpace(plan.Slug) ? plan.Name : plan.Slug);
            if (!string.IsNullOrWhiteSpace(options.OnlyPartRef))
            {
                safeSlug += $"_Piece_{SanitizeFileName(options.OnlyPartRef)}";
            }
            if (Math.Abs(options.Scale - 1.0) > 1e-4)
            {
                int inv = (int)Math.Round(1.0 / options.Scale);
                if (inv > 1) safeSlug += $"_1-{inv}";
            }

            string ext;
            string filter;
            string title;
            switch (format)
            {
                case "stl":
                    ext = ".stl";
                    filter = "Maillage 3D STL Binaire (*.stl)|*.stl";
                    title = "Exporter le modèle 3D en STL (Impression 3D / Slicer)";
                    break;
                case "step":
                    ext = ".step";
                    filter = "Solide CAO STEP AP214 (*.step;*.stp)|*.step;*.stp";
                    title = "Exporter en Solide B-Rep STEP AP214 (Modifiable dans Fusion 360 / SolidWorks / FreeCAD)";
                    break;
                case "fusion_py":
                    ext = "_fusion360.py";
                    filter = "Script API Python Autodesk Fusion 360 (*.py)|*.py";
                    title = "Exporter le Script Paramétrique Python pour Autodesk Fusion 360";
                    break;
                case "obj":
                    ext = ".obj";
                    filter = "Objet 3D Wavefront OBJ + MTL (*.obj)|*.obj";
                    title = "Exporter en Wavefront OBJ + Matériaux MTL";
                    break;
                case "pack_zip":
                default:
                    ext = "_Pack3D_Complet.zip";
                    filter = "Archive Pack 3D Complet (STL + Pièces + STEP + Fusion 360 + BOM) (*.zip)|*.zip";
                    title = "Exporter le Pack 3D & CAO Complet (.zip)";
                    break;
            }

            Directory.CreateDirectory(_defaultExportsDir);
            string targetPath;

            if (quickExport)
            {
                targetPath = Path.Combine(_defaultExportsDir, safeSlug + ext);
            }
            else
            {
                var dlg = new SaveFileDialog
                {
                    Title = title,
                    Filter = filter,
                    InitialDirectory = _defaultExportsDir,
                    FileName = safeSlug + ext,
                    OverwritePrompt = true
                };

                if (dlg.ShowDialog(this) != true)
                {
                    return;
                }
                targetPath = dlg.FileName;
            }

            string summaryMessage;
            switch (format)
            {
                case "stl":
                    CadExporter.WriteBinaryStl(targetPath, plan, options);
                    long stlBytes = new FileInfo(targetPath).Length;
                    long triCount = Math.Max(0, (stlBytes - 84) / 50);
                    summaryMessage = $"STL 3D exporté ({triCount.ToString("N0", CultureInfo.GetCultureInfo("fr-FR"))} triangles) : {Path.GetFileName(targetPath)}";
                    break;
                case "step":
                    CadExporter.WriteStepAp214(targetPath, plan, options);
                    int bodyCount = plan.Items.FindAll(i => i.Kind == "part").Count;
                    summaryMessage = $"Solide CAO STEP AP214 exporté ({bodyCount} corps B-Rep modifiables dans Fusion 360) : {Path.GetFileName(targetPath)}";
                    break;
                case "fusion_py":
                    CadExporter.WriteFusion360PythonScript(targetPath, plan, options);
                    summaryMessage = $"Script paramétrique Fusion 360 (.py) exporté : {Path.GetFileName(targetPath)}";
                    break;
                case "obj":
                    CadExporter.WriteObjAndMtl(targetPath, plan, options);
                    summaryMessage = $"Modèle Wavefront OBJ + MTL exporté : {Path.GetFileName(targetPath)}";
                    break;
                case "pack_zip":
                default:
                    CadExporter.WritePartsZipPackage(targetPath, plan, options);
                    summaryMessage = $"Pack 3D Complet (.zip) généré (STL assemblé + pièces à plat + STEP + Fusion 360 + CSV) : {Path.GetFileName(targetPath)}";
                    break;
            }

            SendToast("success", summaryMessage, targetPath);
        }

        private void HandleExportBomCsv(JsonElement root)
        {
            if (!root.TryGetProperty("plan", out var planElement))
            {
                SendToast("error", "Aucun plan actif.", null);
                return;
            }

            var plan = CadExporter.ParsePlanJson(planElement.GetRawText());
            string safeSlug = SanitizeFileName(string.IsNullOrWhiteSpace(plan.Slug) ? plan.Name : plan.Slug);

            Directory.CreateDirectory(_defaultExportsDir);
            var dlg = new SaveFileDialog
            {
                Title = "Exporter la Fiche de Débit & Quincaillerie (CSV)",
                Filter = "Fichier CSV Excel (*.csv)|*.csv",
                InitialDirectory = _defaultExportsDir,
                FileName = safeSlug + "_Debit_Nomenclature.csv",
                OverwritePrompt = true
            };

            if (dlg.ShowDialog(this) != true)
                return;

            var sb = new StringBuilder();
            sb.AppendLine("Type;Repere;ID;Nom;Forme;Materiau;Quantite;Largeur_mm;Hauteur_mm;Profondeur_mm;Diametre_mm");
            foreach (var p in plan.Parts)
            {
                double w = p.Size.Length > 0 ? p.Size[0] : 0;
                double h = p.Size.Length > 1 ? p.Size[1] : 0;
                double d = p.Size.Length > 2 ? p.Size[2] : 0;
                sb.AppendLine($"PANNEAU;{p.Label};{p.Id};{p.Name};{p.Shape};{p.Material};{p.Qty};{w:F1};{h:F1};{d:F1};0");
            }
            foreach (var h in plan.Hardware)
            {
                sb.AppendLine($"QUINCAILLERIE;{h.Id};{h.Kind};{h.Name} ({h.Spec});fitting;steel;{h.Qty};{h.Len:F1};0;0;{h.Dia:F1}");
            }

            File.WriteAllText(dlg.FileName, sb.ToString(), new UTF8Encoding(true));
            SendToast("success", $"Nomenclature & fiche de débit CSV exportée : {Path.GetFileName(dlg.FileName)}", dlg.FileName);
        }

        // Voix neuronale : la page envoie {action:"speak", text, requestId} et reçoit speak_result ;
        // ok=false lui fait utiliser la voix Windows à la place.
        private async void HandleSpeak(JsonElement root)
        {
            if (!root.TryGetProperty("text", out var t) || t.ValueKind != JsonValueKind.String) return;
            int requestId = root.TryGetProperty("requestId", out var r) && r.TryGetInt32(out int id) ? id : 0;
            string text = t.GetString() ?? "";
            bool ok;
            try { ok = text.Length <= NeuralVoice.MaxTextLength * 2 && await _voice.SpeakAsync(text); }
            catch (Exception) { ok = false; }
            if (WebView?.CoreWebView2 == null) return;
            WebView.CoreWebView2.PostWebMessageAsJson(JsonSerializer.Serialize(new { type = "speak_result", requestId, ok }));
        }

        private void SendToast(string status, string message, string? filePath)
        {
            if (status == "success" && !string.IsNullOrWhiteSpace(filePath))
                _lastExportPath = Path.GetFullPath(filePath);
            if (WebView?.CoreWebView2 == null) return;
            var payload = JsonSerializer.Serialize(new
            {
                type = "export_result",
                status,
                message,
                filePath
            });
            WebView.CoreWebView2.PostWebMessageAsJson(payload);
        }

        private static string SanitizeFileName(string name)
        {
            var sb = new StringBuilder();
            foreach (char c in name)
            {
                if (char.IsLetterOrDigit(c) || c == '-' || c == '_')
                    sb.Append(c);
                else if (c == ' ' || c == '/')
                    sb.Append('_');
            }
            string res = sb.ToString().Trim('_');
            return string.IsNullOrEmpty(res) ? "Modele_Ikehack" : res;
        }
    }
}
