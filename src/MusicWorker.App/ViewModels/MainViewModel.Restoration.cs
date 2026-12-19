using System.Globalization;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using MusicWorker.App.Services;
using MusicWorker.Core.Dsp;
using MusicWorker.Core.Editing;
using MusicWorker.Core.Effects;

namespace MusicWorker.App.ViewModels;

/// <summary>Restaurierung: Knackser/Knistern, Übersteuerung und Brummen entfernen, Störgeräusche im Spektrum reparieren.</summary>
public sealed partial class MainViewModel
{
    /// <summary>Im Spektrogramm mit Strg+Ziehen markierter Frequenzbereich (null = alle Frequenzen).</summary>
    [ObservableProperty]
    private FrequencyBand? _spectralBand;

    public string SpectralBandText => SpectralBand is { } band
        ? $"{FormatHz(band.LowHz)} – {FormatHz(band.HighHz)}"
        : "alle Frequenzen";

    partial void OnSpectralBandChanged(FrequencyBand? value)
    {
        OnPropertyChanged(nameof(SpectralBandText));
        RepairSpectrumCommand.NotifyCanExecuteChanged();
        EraseSpectrumCommand.NotifyCanExecuteChanged();
    }

    [RelayCommand(CanExecute = nameof(CanUseAudio))]
    private async Task DeclickAsync()
    {
        var answer = _dialogs.AskParameters(new ParameterRequest(
            "Knackser und Knistern entfernen",
            "Findet kurze Störungen – Knackser und Knistern von Schallplatten oder Kassetten, Klicks von Schnitten – und " +
            "berechnet diese Stellen aus dem Klang davor und danach neu. Wirkt auf die Auswahl, ohne Auswahl auf die ganze Datei.",
            [
                new SliderParameter("Empfindlichkeit", 1, 10, 5, 0.5, "", "Höher = findet auch leises Knistern (kann bei sehr spitzen Klängen wie Schlagzeug zu viel erwischen)."),
                new SliderParameter("Länge bis", 0.5, 5, 2, 0.1, "ms", "Längere Störungen bleiben unangetastet. 2 ms passt für die meisten Knackser."),
            ]));
        if (answer is null)
        {
            return;
        }

        var effect = new DeclickEffect(answer[0], answer[1]);
        if (await ApplyEffectAsync(effect))
        {
            StatusText = effect.RepairedClicks switch
            {
                0 => "Keine Knackser gefunden – versuche eine höhere Empfindlichkeit.",
                1 => "1 Knackser entfernt.",
                var n => $"{n} Knackser entfernt.",
            };
        }
    }

    /// <summary>Markierte Stelle (und ggf. Frequenzbereich) mit dem Klang der Umgebung ersetzen oder leiser machen.</summary>
    [RelayCommand(CanExecute = nameof(CanRepairSpectrum))]
    private async Task RepairSpectrumAsync()
    {
        var selection = Selection;
        var answer = _dialogs.AskParameters(new ParameterRequest(
            "Störgeräusch entfernen",
            $"Bereich: {FormatFrame(selection.Start)} – {FormatFrame(selection.End)}, Frequenzen: {SpectralBandText}.\n\n" +
            "Tipp: Im Spektrogramm (Menü „Tonhöhe & Spektrum“) mit Strg+Ziehen nur die Störung markieren – z. B. das " +
            "Klingeln eines Telefons. Dann bleibt alles andere unverändert.",
            [
                new ChoiceParameter("Vorgehen", ["Durch den Klang davor und danach ersetzen", "Nur leiser machen"], 0,
                    "„Ersetzen“ eignet sich für Husten, Klingeln, Stuhlknarren; „Leiser“ für gleichmäßige Störungen."),
                new SliderParameter("Höchstens leiser um", 6, 60, 30, 1, "dB"),
            ]));
        if (answer is null)
        {
            return;
        }

        await RunSpectralRepairAsync(answer[0] < 0.5 ? SpectralRepairMode.Replace : SpectralRepairMode.Attenuate, answer[1]);
    }

    /// <summary>Spektraler Radierer: markierte Stelle ohne Rückfrage durch den Klang davor und danach ersetzen (Umschalt+Entf).</summary>
    [RelayCommand(CanExecute = nameof(CanRepairSpectrum))]
    private Task EraseSpectrumAsync() => RunSpectralRepairAsync(SpectralRepairMode.Replace, 60);

    private async Task RunSpectralRepairAsync(SpectralRepairMode mode, double reductionDb)
    {
        var selection = Selection;
        StopPlayback();
        int context = (int)(SpectralRepairEffect.ContextSeconds * Buffer.SampleRate * 1.5);
        int regionStart = Math.Max(0, selection.Start - context);
        int regionEnd = Math.Min(Buffer.FrameCount, selection.End + context);
        var band = SpectralBand;
        IAudioEffect effect = new SpectralRepairEffect(
            selection.Start - regionStart, selection.End - regionStart,
            band?.LowHz ?? 0, band?.HighHz ?? Buffer.SampleRate / 2.0, mode, reductionDb);
        if (!EditsAllChannels)
        {
            effect = new ChannelEffect(effect, EditLeft ? [0] : [1]);
        }

        var region = new SelectionRange(regionStart, regionEnd);
        var input = Buffer.Slice(region.Start, region.Length);
        IsBusy = true;
        StatusText = "Störgeräusch wird entfernt …";
        try
        {
            var output = await Task.Run(() => effect.Apply(input));
            _editor.ApplyEffectResult(effect.Name, region, output);
            _editor.Selection = selection;
            StatusText = $"{effect.Name} ✓ – mit Strg+Z rückgängig.";
        }
        catch (Exception ex)
        {
            StatusText = "Störgeräusch entfernen fehlgeschlagen.";
            _dialogs.ShowError(ex.Message);
        }
        finally
        {
            IsBusy = false;
        }
    }

    /// <summary>Declipper: übersteuerte (abgeschnittene) Spitzen nachbilden.</summary>
    [RelayCommand(CanExecute = nameof(CanUseAudio))]
    private async Task DeclipAsync()
    {
        var target = HasSelection ? Buffer.Slice(Selection.Start, Selection.Length) : Buffer;
        double share = DeclipEffect.ClippedShare(target);
        string finding = share < 0.0001
            ? "Es sind kaum übersteuerte Stellen zu finden – die Reparatur wird wenig ändern."
            : $"Etwa {share * 100:0.##} % der Samples kleben an der Aussteuerungsgrenze.";
        var answer = _dialogs.AskParameters(new ParameterRequest(
            "Übersteuerung reparieren",
            "War die Aufnahme zu laut, sind die Wellenspitzen „abgeschnitten“ – das klingt kratzig und verzerrt. MusicWorker " +
            "bildet die fehlenden Spitzen aus dem Verlauf davor und danach nach. Wirkt auf die Auswahl, ohne Auswahl auf die ganze Datei.\n\n" + finding,
            [
                new SliderParameter("Grenze", 90, 99.9, 98, 0.1, "%", "Ab wie viel Prozent des Höchstwerts eine flache Stelle als abgeschnitten gilt. Tiefer = findet mehr."),
                new ChoiceParameter("Danach", ["Leiser machen, damit nichts übersteuert", "Lautstärke nicht ändern"], 0,
                    "Die nachgebildeten Spitzen sind höher als vorher. Ohne Leisermachen würden sie beim Speichern wieder abgeschnitten."),
            ]));
        if (answer is null)
        {
            return;
        }

        var effect = new DeclipEffect(answer[0] / 100, answer[1] < 0.5);
        if (await ApplyEffectAsync(effect))
        {
            string gain = effect.GainReductionDb > 0.05 ? $", {effect.GainReductionDb:0.0} dB leiser gemacht" : "";
            StatusText = effect.RepairedRuns switch
            {
                0 => "Keine abgeschnittenen Stellen gefunden – versuche eine tiefere Grenze.",
                1 => $"1 übersteuerte Stelle repariert{gain}.",
                var n => $"{n} übersteuerte Stellen repariert{gain}.",
            };
        }
    }

    /// <summary>Netzbrummen (50/60 Hz und Obertöne) entfernen.</summary>
    [RelayCommand(CanExecute = nameof(CanUseAudio))]
    private async Task RemoveHumAsync()
    {
        var answer = _dialogs.AskParameters(new ParameterRequest(
            "Brummen entfernen",
            "Entfernt das tiefe Netzbrummen, das durch Erdschleifen oder schlecht abgeschirmte Kabel entsteht – samt seinen " +
            "Obertönen. Sehr schmale Filter treffen nur das Brummen, die Musik daneben bleibt erhalten. " +
            "Wirkt auf die Auswahl, ohne Auswahl auf die ganze Datei.",
            [
                new ChoiceParameter("Netzfrequenz", ["Automatisch erkennen", "50 Hz (Europa)", "60 Hz (Amerika, Teile Japans)"], 0),
                new SliderParameter("Obertöne", 1, 12, 6, 1, "", "Mehr Obertöne entfernen auch ein „surrendes“ Brummen. Für reines tiefes Brummen reichen 2–3."),
            ]));
        if (answer is null)
        {
            return;
        }

        var frequency = (int)Math.Round(answer[0]) switch
        {
            1 => HumFrequency.Hz50,
            2 => HumFrequency.Hz60,
            _ => HumFrequency.Auto,
        };
        var effect = new HumRemovalEffect(frequency, (int)Math.Round(answer[1]));
        if (await ApplyEffectAsync(effect))
        {
            StatusText = $"Brummen bei {effect.UsedFrequency:0} Hz und {effect.Harmonics - 1} Obertönen entfernt – mit Strg+Z rückgängig.";
        }
    }

    private bool CanRepairSpectrum() => CanUseAudio() && HasSelection;
}
