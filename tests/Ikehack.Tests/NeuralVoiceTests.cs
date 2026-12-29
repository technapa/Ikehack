using System.Text;
using Ikehack;
using Xunit;

namespace Ikehack.Tests;

/// Recette du 2026-12-11, test 2 : la voix Windows « fait très IA ». Voix neuronale hors ligne
/// (sherpa-onnx + Piper siwis), avec retour à la voix Windows si elle est absente ou échoue.
public class NeuralVoiceTests
{
    static NeuralVoiceTests() => Encoding.RegisterProvider(CodePagesEncodingProvider.Instance);

    [Theory]
    [InlineData("  Posez   le panneau\tsur le tapis ", "Posez le panneau sur le tapis")]
    [InlineData("--vits-model=evil.onnx Bonjour", "vits-model=evil.onnx Bonjour")]
    [InlineData("Vissez l’équerre « ici » — 80×202…", "Vissez l'équerre \" ici \" - 80x202.")]
    [InlineData("ligne1\r\nligne2\u2028ligne3\0", "ligne1 ligne2 ligne3")]
    public void Text_from_the_page_is_cleaned(string input, string expected)
    {
        Assert.Equal(expected, NeuralVoice.CleanText(input));
    }

    [Fact]
    public void Text_is_bounded()
    {
        Assert.Equal(NeuralVoice.MaxTextLength, NeuralVoice.CleanText(new string('a', 10_000)).Length);
        Assert.Equal("", NeuralVoice.CleanText(null));
    }

    [Theory]
    [InlineData(1252)]
    [InlineData(1250)]
    public void French_text_survives_the_ansi_command_line(int codePage)
    {
        const string text = "Vissez les tiges d'excentrique : côtés, extrémités, butée, à, ç, œ, ù, ê.";
        string? carried = NeuralVoice.EncodeForAnsiArgv(text, codePage);
        if (codePage == 1250 && carried == null) return; // page qui ne peut pas porter ces octets : voix Windows
        Assert.NotNull(carried);
        // Windows convertit l'argument dans la page ANSI : on doit retrouver l'UTF-8 exact.
        var ansi = Encoding.GetEncoding(codePage);
        Assert.Equal(Encoding.UTF8.GetBytes(text), ansi.GetBytes(carried!));
    }

    [Fact]
    public void Utf8_code_page_passes_text_unchanged_and_unsupported_page_falls_back()
    {
        Assert.Equal("été", NeuralVoice.EncodeForAnsiArgv("été", 65001));
        Assert.Null(NeuralVoice.EncodeForAnsiArgv("été", 99999));
    }

    [Fact]
    public void Missing_voice_folder_is_reported_unavailable()
    {
        var voice = new NeuralVoice(Path.Combine(Path.GetTempPath(), "ikehack-pas-de-voix"), Path.GetTempPath());
        Assert.False(voice.IsAvailable);
    }

    /// Vérification de bout en bout quand le dossier Voice est présent (poste de développement) :
    /// le moteur doit recevoir les accents intacts et produire un WAV.
    [Fact]
    public async Task Engine_receives_accents_intact_when_voice_is_installed()
    {
        string dir = Path.Combine(TestHelpers.RepoRoot(), "Voice");
        var voice = new NeuralVoice(dir, Path.GetTempPath());
        if (!voice.IsAvailable) return; // dossier absent (CI) : préparé par tools/fetch_voice.py

        const string text = "Posez les côtés sur le tapis, extrémités vers le haut.";
        string? arg = NeuralVoice.EncodeForAnsiArgv(text, NeuralVoice.AnsiCodePage);
        Assert.NotNull(arg);
        string wav = Path.Combine(Path.GetTempPath(), $"ikehack-test-{Guid.NewGuid():N}.wav");
        try
        {
            var (ok, log) = await voice.SynthesizeAsync(arg!, wav);
            Assert.True(ok, log);
            Assert.DoesNotContain("Non UTF8", log);
            Assert.Contains("The text is: " + text, log);
            Assert.True(new FileInfo(wav).Length > 10_000);
        }
        finally
        {
            if (File.Exists(wav)) File.Delete(wav);
        }
    }

    [Fact]
    public void Page_uses_the_neural_voice_with_windows_fallback()
    {
        string js = File.ReadAllText(Path.Combine(TestHelpers.RepoRoot(), "Assets", "app.js"));
        Assert.Contains("action: \"speak\"", js);
        Assert.Contains("if (!data.ok) speakWithBrowser(pending.chunks);", js);
        Assert.Contains("filter(v => v.localService === true)", js);
        Assert.Contains("if (!voice)", js);
        Assert.Contains("utter.voice = voice;", js);
        string host = File.ReadAllText(Path.Combine(TestHelpers.RepoRoot(), "MainWindow.xaml.cs"));
        Assert.Contains("case \"speak\":", host);
        Assert.Contains("JsonValueKind.String", host);
    }
}
