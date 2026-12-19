using System.Globalization;
using System.IO;
using CommunityToolkit.Mvvm.Input;
using MusicWorker.App.Services;
using MusicWorker.Core.Dsp;

namespace MusicWorker.App.ViewModels;

/// <summary>Instrumente getrennt regeln (Schlagzeug, Bass, Gitarren &amp; Rest) – ohne KI.</summary>
public partial class MainViewModel
{
    private static readonly string[] InstrumentPresets =
    [
        "Eigene Einstellung (Regler unten)",
        "Ohne Schlagzeug – zum Mittrommeln",
        "Ohne Bass – zum Mitspielen am Bass",
        "Ohne Gitarren & Rest – nur Rhythmusgruppe",
        "Nur Schlagzeug",
        "Nur Bass",
    ];

    private (double Drums, double Bass, double Others, double Crossover, int Mode) _instruments = (0, 0, 0, InstrumentSplitter.DefaultBassCrossoverHz, 0);

    /// <summary>Lautstärken (dB) einer Schnellwahl; null = Regler verwenden.</summary>
    internal static (double Drums, double Bass, double Others)? InstrumentPreset(int index)
    {
        const double off = InstrumentBalanceEffect.OffDb;
        return index switch
        {
            1 => (off, 0, 0),
            2 => (0, off, 0),
            3 => (0, 0, off),
            4 => (0, off, off),
            5 => (off, 0, off),
            _ => null,
        };
    }

    /// <summary>Schlagzeug, Bass sowie Gitarren &amp; Rest einer fertigen Aufnahme getrennt lauter oder leiser machen.</summary>
    [RelayCommand(CanExecute = nameof(CanUseAudio))]
    private async Task BalanceInstrumentsAsync()
    {
        var values = _dialogs.AskParameters(new ParameterRequest(
            "Instrumente getrennt regeln",
            "Macht Schlagzeug, Bass sowie Gitarren & Rest einer fertigen Aufnahme getrennt lauter oder leiser – ohne KI, direkt auf deinem Rechner. " +
            "Erkannt wird am Klang: Schläge sind kurz, Bass ist tief und gehalten, alles andere (Gitarren, Keyboards, Gesang) landet bei „Gitarren & Rest“. " +
            "Die Trennung ist nicht perfekt – ganz ausgeschaltete Anteile können leise durchklingen. Wirkt auf die Auswahl, ohne Auswahl auf die ganze Datei.",
            [
                new ChoiceParameter("Ergebnis",
                    ["Lautstärken direkt anwenden", "Als drei Spuren ins Mischpult (beim Abspielen regeln)"], _instruments.Mode,
                    "Im Mischpult trennt MusicWorker nur einmal – danach regelst du mit den Fadern, während die Musik läuft."),
                new ChoiceParameter("Schnellwahl", InstrumentPresets, 0, "Eine Schnellwahl ersetzt die drei Lautstärke-Regler."),
                new SliderParameter("Schlagzeug", InstrumentBalanceEffect.OffDb, 12, _instruments.Drums, 1, "dB", "Ganz links (-40) = aus. 0 = unverändert."),
                new SliderParameter("Bass", InstrumentBalanceEffect.OffDb, 12, _instruments.Bass, 1, "dB", "Ganz links (-40) = aus. 0 = unverändert."),
                new SliderParameter("Gitarren & Rest", InstrumentBalanceEffect.OffDb, 12, _instruments.Others, 1, "dB", "Enthält auch Gesang, Keyboards und Bläser."),
                new SliderParameter("Bass-Grenze", 80, 400, _instruments.Crossover, 10, "Hz",
                    "Gehaltene Töne unterhalb dieser Frequenz zählen als Bass. Standard: 180 Hz. Höher = mehr tiefe Gitarre/Klavier beim Bass."),
            ]));
        if (values is null)
        {
            return;
        }

        int mode = (int)values[0];
        var (drums, bass, rest) = InstrumentPreset((int)values[1]) ?? (values[2], values[3], values[4]);
        double crossover = values[5];
        _instruments = ((int)values[1] == 0 ? values[2] : _instruments.Drums, (int)values[1] == 0 ? values[3] : _instruments.Bass,
            (int)values[1] == 0 ? values[4] : _instruments.Others, crossover, mode);

        var progress = new Progress<double>(p =>
        {
            if (IsBusy)
            {
                StatusText = string.Format(CultureInfo.CurrentCulture, "Instrumente werden getrennt … {0:0} %", p * 100);
            }
        });

        if (mode == 0)
        {
            if (Math.Abs(drums) < 0.01 && Math.Abs(bass) < 0.01 && Math.Abs(rest) < 0.01)
            {
                StatusText = "Alle drei Regler stehen auf 0 dB – es gibt nichts zu ändern.";
                return;
            }

            await ApplyEffectAsync(new InstrumentBalanceEffect(drums, bass, rest, crossover, progress));
            return;
        }

        StopPlayback();
        var range = _editor.EffectRange;
        var input = Buffer.Slice(range.Start, range.Length);
        IsBusy = true;
        StatusText = "Instrumente werden getrennt …";
        try
        {
            var parts = await Task.Run(() => InstrumentSplitter.Split(input, crossover, progress));
            string name = Path.GetFileNameWithoutExtension(FileName);
            name = string.IsNullOrWhiteSpace(name) ? "Song" : name;
            var group = Mixer.AddInstrumentTracks(parts, name, drums, bass, rest);
            SelectedMainTab = 1;
            StatusText = $"Schlagzeug, Bass sowie Gitarren & Rest liegen jetzt als drei Spuren in der Gruppe „{group.Name}“ im Mischpult.";
        }
        catch (Exception ex)
        {
            StatusText = "Die Trennung ist fehlgeschlagen.";
            _dialogs.ShowError($"Die Instrumente konnten nicht getrennt werden.\n\n{ex.Message}");
        }
        finally
        {
            IsBusy = false;
        }
    }
}
