using System.Diagnostics;
using System.IO;
using System.Runtime.InteropServices;
using System.Text;

namespace Ikehack
{
    /// <summary>
    /// Voix française neuronale hors ligne : moteur sherpa-onnx (programme séparé, Voice\) et voix Piper « siwis ».
    /// Le texte est synthétisé dans un fichier WAV temporaire puis lu par l'appli. Sans le dossier Voice\
    /// ou en cas d'échec, la page retombe sur la synthèse vocale de Windows.
    /// </summary>
    internal sealed class NeuralVoice : IDisposable
    {
        internal const int MaxTextLength = 1200;
        private static readonly TimeSpan SynthesisTimeout = TimeSpan.FromSeconds(30);

        private readonly string _voiceDir;
        private readonly string _tempDir;
        private System.Media.SoundPlayer? _player;
        private Process? _running;
        private int _generation;

        static NeuralVoice()
        {
            // Pages de code Windows (1252…) : nécessaires à EncodeForAnsiArgv sous .NET 8.
            Encoding.RegisterProvider(CodePagesEncodingProvider.Instance);
        }

        internal NeuralVoice(string voiceDir, string tempDir)
        {
            _voiceDir = voiceDir;
            _tempDir = tempDir;
        }

        internal string EnginePath => Path.Combine(_voiceDir, "sherpa-onnx-offline-tts.exe");
        private string ModelDir => Path.Combine(_voiceDir, "siwis");

        internal bool IsAvailable =>
            File.Exists(EnginePath) &&
            File.Exists(Path.Combine(ModelDir, "fr_FR-siwis-medium.onnx")) &&
            File.Exists(Path.Combine(ModelDir, "tokens.txt")) &&
            Directory.Exists(Path.Combine(ModelDir, "espeak-ng-data"));

        /// Nettoie le texte reçu de la page : caractères de contrôle retirés, ponctuation typographique
        /// simplifiée, espaces réduits, longueur bornée, et pas de tiret en tête (sinon le moteur
        /// le prendrait pour une option de ligne de commande).
        internal static string CleanText(string? text)
        {
            if (string.IsNullOrEmpty(text)) return "";
            var sb = new StringBuilder(Math.Min(text.Length, MaxTextLength));
            foreach (char raw in text.Normalize(NormalizationForm.FormC))
            {
                char c = raw switch
                {
                    '’' or '‘' or 'ʼ' => '\'',
                    '“' or '”' or '«' or '»' => '"',
                    '–' or '—' => '-',
                    ' ' or ' ' or ' ' => ' ',
                    '…' => '.',
                    '×' => 'x',
                    _ => raw,
                };
                if (char.IsControl(c) || char.IsSurrogate(c) || c == (char)0x2028 || c == (char)0x2029) c = ' ';
                if (c == ' ' && (sb.Length == 0 || sb[^1] == ' ')) continue;
                sb.Append(c);
                if (sb.Length >= MaxTextLength) break;
            }
            return sb.ToString().Trim().TrimStart('-', ' ');
        }

        /// Le moteur lit ses arguments dans la page de code ANSI de Windows mais attend de l'UTF-8 :
        /// on lui passe donc une chaîne dont la conversion en ANSI redonne exactement les octets UTF-8
        /// du texte. Renvoie null si cette page de code ne le permet pas (la page utilise alors la voix Windows).
        internal static string? EncodeForAnsiArgv(string text, int ansiCodePage)
        {
            if (ansiCodePage == 65001) return text;
            Encoding ansi;
            try
            {
                ansi = Encoding.GetEncoding(ansiCodePage, EncoderFallback.ExceptionFallback, DecoderFallback.ExceptionFallback);
            }
            catch (Exception) { return null; }

            byte[] utf8 = Encoding.UTF8.GetBytes(text);
            try
            {
                string carried = ansi.GetString(utf8);
                return ansi.GetBytes(carried).AsSpan().SequenceEqual(utf8) ? carried : null;
            }
            catch (Exception) { return null; }
        }

        [DllImport("kernel32.dll")]
        private static extern int GetACP();

        internal static int AnsiCodePage => GetACP();

        /// Synthétise et joue le texte. Renvoie false si la voix neuronale n'a pas pu parler
        /// (la page bascule alors sur la voix Windows).
        internal async Task<bool> SpeakAsync(string? text)
        {
            int generation = Interlocked.Increment(ref _generation);
            Stop(keepGeneration: true);

            string clean = CleanText(text);
            if (clean.Length == 0 || !IsAvailable) return false;
            string? arg = EncodeForAnsiArgv(clean, AnsiCodePage);
            if (arg == null) return false;

            Directory.CreateDirectory(_tempDir);
            string wav = Path.Combine(_tempDir, $"voix-{Guid.NewGuid():N}.wav");
            var (ok, _) = await SynthesizeAsync(arg, wav, track: true);
            if (!ok) return false;
            if (generation != Volatile.Read(ref _generation)) return true; // remplacé par une demande plus récente
            try
            {
                _player = new System.Media.SoundPlayer(wav);
                _player.Play();
            }
            catch (Exception ex) when (ex is IOException or InvalidOperationException or TimeoutException)
            {
                return false;
            }
            CleanupOldFiles(wav);
            return true;
        }

        /// Lance le moteur sur un texte déjà préparé (EncodeForAnsiArgv) et écrit le WAV.
        /// Renvoie aussi le journal du moteur (utile aux tests : il répète le texte reçu).
        internal async Task<(bool ok, string log)> SynthesizeAsync(string argText, string wavPath, bool track = false)
        {
            var psi = new ProcessStartInfo
            {
                FileName = EnginePath,
                WorkingDirectory = _voiceDir,
                UseShellExecute = false,
                CreateNoWindow = true,
                RedirectStandardOutput = true,
                RedirectStandardError = true,
                StandardOutputEncoding = Encoding.UTF8,
                StandardErrorEncoding = Encoding.UTF8,
            };
            psi.ArgumentList.Add("--vits-model=" + Path.Combine(ModelDir, "fr_FR-siwis-medium.onnx"));
            psi.ArgumentList.Add("--vits-tokens=" + Path.Combine(ModelDir, "tokens.txt"));
            psi.ArgumentList.Add("--vits-data-dir=" + Path.Combine(ModelDir, "espeak-ng-data"));
            psi.ArgumentList.Add("--num-threads=2");
            psi.ArgumentList.Add("--output-filename=" + wavPath);
            psi.ArgumentList.Add(argText);

            try
            {
                using var proc = Process.Start(psi);
                if (proc == null) return (false, "");
                if (track) _running = proc;
                var drainOut = proc.StandardOutput.ReadToEndAsync();
                var drainErr = proc.StandardError.ReadToEndAsync();
                using var cts = new CancellationTokenSource(SynthesisTimeout);
                try { await proc.WaitForExitAsync(cts.Token); }
                catch (OperationCanceledException) { TryKill(proc); return (false, "délai dépassé"); }
                string log = await drainOut + await drainErr;
                return (proc.ExitCode == 0 && File.Exists(wavPath), log);
            }
            catch (Exception ex) when (ex is System.ComponentModel.Win32Exception or IOException or InvalidOperationException)
            {
                return (false, ex.Message);
            }
            finally
            {
                if (track) _running = null;
            }
        }

        internal void Stop() => Stop(keepGeneration: false);

        private void Stop(bool keepGeneration)
        {
            if (!keepGeneration) Interlocked.Increment(ref _generation);
            try { _player?.Stop(); } catch (InvalidOperationException) { }
            _player?.Dispose();
            _player = null;
            if (_running is { } p) TryKill(p);
        }

        private static void TryKill(Process p)
        {
            try { if (!p.HasExited) p.Kill(); } catch (Exception) { }
        }

        private void CleanupOldFiles(string keep)
        {
            try
            {
                foreach (var f in Directory.EnumerateFiles(_tempDir, "voix-*.wav"))
                    if (!string.Equals(f, keep, StringComparison.OrdinalIgnoreCase))
                        try { File.Delete(f); } catch (IOException) { } catch (UnauthorizedAccessException) { }
            }
            catch (IOException) { }
        }

        public void Dispose()
        {
            Stop();
            try { if (Directory.Exists(_tempDir)) Directory.Delete(_tempDir, true); } catch (Exception) { }
        }
    }
}
