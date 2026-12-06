using MusicWorker.Core.Audio;
using MusicWorker.Core.Dsp;

namespace MusicWorker.Core.Analysis;

/// <summary>Ergebnis des Abgleichs einer Aufnahme mit einer Referenz.</summary>
/// <param name="Offset">
/// So weit nach dem Anfang der Referenz muss die Aufnahme beginnen, damit beide übereinanderliegen
/// (negativ: die Aufnahme hat früher begonnen). Gilt für die Aufnahme nach dem Driftausgleich mit <paramref name="Speed"/>.
/// </param>
/// <param name="OffsetWithoutDriftCorrection">Versatz, wenn die Drift nicht ausgeglichen wird (passt am besten in der Mitte).</param>
/// <param name="Confidence">Wie eindeutig der Treffer ist (0 = unsicher … 1 = eindeutig).</param>
/// <param name="DriftPpm">So viele Millionstel läuft die Aufnahme schneller als die Referenz (0 = keine Drift erkannt).</param>
/// <param name="Speed">Faktor für <see cref="Resampler.ChangeSpeed"/>, der die Drift ausgleicht (1 = nichts zu tun).</param>
public sealed record SyncResult(TimeSpan Offset, TimeSpan OffsetWithoutDriftCorrection, double Confidence, double DriftPpm, double Speed)
{
    /// <summary>Unterhalb dieser Sicherheit sollte das Ergebnis geprüft werden.</summary>
    public const double ReliableConfidence = 0.25;

    public bool IsReliable => Confidence >= ReliableConfidence;

    public bool HasDrift => Math.Abs(Speed - 1) > 1e-9;

    public static SyncResult None { get; } = new(TimeSpan.Zero, TimeSpan.Zero, 0, 0, 1);
}

/// <summary>
/// Gleicht mehrere Aufnahmen desselben Stücks zeitlich ab (z. B. Handy, Rekorder und Mischpult-Mitschnitt).
/// <list type="number">
/// <item>Grob: Die Einsätze (spektraler Fluss, 10-ms-Raster) beider Aufnahmen werden über die ganze Länge
/// korreliert – das ist unabhängig von Lautstärke, Mikrofon und Raumklang.</item>
/// <item>Fein: An den besten Kandidaten wird die Wellenform mit GCC-PHAT (nur Phase, Betrag ausgeblendet)
/// auf ein Sample genau verglichen.</item>
/// <item>Drift: Bei langer Überlappung wird der Versatz am Anfang und am Ende gemessen; laufen die Geräte
/// unterschiedlich schnell, ergibt das einen Geschwindigkeitsfaktor.</item>
/// </list>
/// </summary>
public static class AudioSync
{
    private const double FeatureRate = 100; // Merkmale pro Sekunde
    private const double FineWindowSeconds = 8;
    private const double DriftMinimumSpanSeconds = 40;
    private const double DriftThresholdPpm = 5;
    private const double DriftMaximumPpm = 2000;

    /// <summary>Ermittelt, wie <paramref name="other"/> gegenüber <paramref name="reference"/> liegt.</summary>
    public static SyncResult Analyze(AudioBuffer reference, AudioBuffer other, bool detectDrift = true, CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(reference);
        ArgumentNullException.ThrowIfNull(other);
        if (reference.FrameCount < reference.SampleRate / 2 || other.FrameCount < other.SampleRate / 2)
        {
            return SyncResult.None;
        }

        var refSource = new MonoSource(reference);
        var otherSource = new MonoSource(other);

        // 1. Grob über die Einsätze
        var refFlux = Flux(refSource, cancellationToken);
        var otherFlux = Flux(otherSource, cancellationToken);
        var candidates = CoarseCandidates(refFlux, otherFlux, 3);
        if (candidates.Count == 0)
        {
            return SyncResult.None;
        }

        // 2. Fein: bester Kandidat nach GCC-PHAT in der Mitte der Überlappung
        double refLength = reference.FrameCount / (double)reference.SampleRate;
        double otherLength = other.FrameCount / (double)other.SampleRate;
        Fine? best = null;
        foreach (double coarse in candidates)
        {
            cancellationToken.ThrowIfCancellationRequested();
            var (start, end) = Overlap(refLength, otherLength, coarse);
            if (end - start < 0.5)
            {
                continue;
            }

            double margin = Margin(end - start);
            var fine = Refine(refSource, otherSource, coarse, (start + end) / 2, Math.Min(FineWindowSeconds, end - start), margin);
            if (best is null || fine.Peak > best.Value.Peak)
            {
                best = fine;
            }
        }

        if (best is not { } middle)
        {
            return SyncResult.None;
        }

        var offset = TimeSpan.FromSeconds(middle.Offset);
        double confidence = middle.Confidence;
        if (!detectDrift)
        {
            return new SyncResult(offset, offset, confidence, 0, 1);
        }

        // 3. Drift: Versatz nahe Anfang und Ende der Überlappung messen
        var (s, e) = Overlap(refLength, otherLength, middle.Offset);
        double window = Math.Min(FineWindowSeconds, (e - s) / 4);
        double t1 = s + window;
        double t2 = e - window;
        if (t2 - t1 < DriftMinimumSpanSeconds)
        {
            return new SyncResult(offset, offset, confidence, 0, 1);
        }

        double driftMargin = Margin(e - s);
        var early = Refine(refSource, otherSource, middle.Offset, t1, window, driftMargin);
        var late = Refine(refSource, otherSource, middle.Offset, t2, window, driftMargin);
        if (early.Confidence < SyncResult.ReliableConfidence || late.Confidence < SyncResult.ReliableConfidence)
        {
            return new SyncResult(offset, offset, confidence, 0, 1);
        }

        // Versatz o(t) = t − u(t); bei konstantem Gangunterschied ist o linear in t mit Steigung 1 − k.
        double slope = (late.Offset - early.Offset) / (t2 - t1);
        double ppm = slope * 1e6;
        if (Math.Abs(ppm) < DriftThresholdPpm || Math.Abs(ppm) > DriftMaximumPpm)
        {
            return new SyncResult(offset, offset, confidence, 0, 1);
        }

        double speed = 1 - slope;
        double offsetAtZero = early.Offset - (slope * t1);
        double corrected = offsetAtZero / speed;
        double middleOffset = offsetAtZero + (slope * (s + e) / 2);
        return new SyncResult(
            TimeSpan.FromSeconds(corrected),
            TimeSpan.FromSeconds(middleOffset),
            Math.Min(confidence, Math.Min(early.Confidence, late.Confidence)),
            ppm,
            speed);
    }

    /// <summary>Gleicht die Drift aus (liefert die Aufnahme unverändert, wenn keine erkannt wurde).</summary>
    public static AudioBuffer CorrectDrift(AudioBuffer other, SyncResult result)
    {
        ArgumentNullException.ThrowIfNull(other);
        ArgumentNullException.ThrowIfNull(result);
        return result.HasDrift ? Resampler.ChangeSpeed(other, result.Speed) : other;
    }

    /// <summary>Überlappung in Sekunden der Referenz, wenn die Aufnahme um <paramref name="offset"/> versetzt liegt.</summary>
    private static (double Start, double End) Overlap(double refLength, double otherLength, double offset) =>
        (Math.Max(0, offset), Math.Min(refLength, offset + otherLength));

    /// <summary>Suchbereich um den Grobwert: Rasterungenauigkeit plus mögliche Drift über die halbe Überlappung.</summary>
    private static double Margin(double overlapSeconds) => Math.Clamp(0.06 + (400e-6 * overlapSeconds / 2), 0.06, 2.0);

    /// <param name="Peak">Höhe des Gipfels über dem Grundrauschen der Korrelation.</param>
    private readonly record struct Fine(double Offset, double Peak, double Confidence);

    /// <summary>
    /// GCC-PHAT um <paramref name="estimate"/> (± <paramref name="margin"/> s) mit einem Fenster der Referenz
    /// um <paramref name="center"/>.
    /// </summary>
    private static Fine Refine(MonoSource reference, MonoSource other, double estimate, double center, double windowSeconds, double margin)
    {
        int rate = reference.Rate;
        int w = Math.Max(64, (int)(windowSeconds * rate));
        int m = Math.Max(8, (int)Math.Ceiling(margin * rate));
        int start = (int)Math.Round((center * rate) - (w / 2.0));
        int n = NextPowerOfTwo(w + (2 * m));
        var xr = new double[n];
        var xi = new double[n];
        var yr = new double[n];
        var yi = new double[n];

        // Weiches Fenster (Hann), damit die Ränder keine falschen Treffer erzeugen.
        for (int i = 0; i < w; i++)
        {
            double hann = 0.5 - (0.5 * Math.Cos(2 * Math.PI * i / (w - 1)));
            xr[i] = reference.At(start + i) * hann;
        }

        // y[j] = Aufnahme zur Referenzzeit (start − m + j)/rate − estimate
        for (int j = 0; j < w + (2 * m); j++)
        {
            double t = ((start - m + j) / (double)rate) - estimate;
            yr[j] = other.AtTime(t);
        }

        Fft.Transform(xr, xi);
        Fft.Transform(yr, yi);
        double maxMagnitude = 0;
        for (int k = 0; k < n; k++)
        {
            // conj(X)·Y, nur die Phase behalten
            double re = (xr[k] * yr[k]) + (xi[k] * yi[k]);
            double im = (xr[k] * yi[k]) - (xi[k] * yr[k]);
            double magnitude = Math.Sqrt((re * re) + (im * im));
            maxMagnitude = Math.Max(maxMagnitude, magnitude);
            xr[k] = re;
            xi[k] = im;
        }

        if (maxMagnitude <= 0)
        {
            return new Fine(estimate, 0, 0);
        }

        double floor = maxMagnitude * 1e-6; // Stille nicht hochverstärken
        for (int k = 0; k < n; k++)
        {
            double magnitude = Math.Sqrt((xr[k] * xr[k]) + (xi[k] * xi[k]));
            double scale = 1 / Math.Max(magnitude, floor);
            xr[k] *= scale;
            xi[k] = -xi[k] * scale; // Konjugieren für die Rücktransformation
        }

        Fft.Transform(xr, xi);

        // c[k] = Σ x[i]·y[i + k]; k = m − d mit d = Abweichung vom Schätzwert in Samples
        int bestK = 0;
        double peak = double.NegativeInfinity;
        for (int k = 0; k <= 2 * m; k++)
        {
            if (xr[k] > peak)
            {
                peak = xr[k];
                bestK = k;
            }
        }

        int guard = Math.Max(2, rate / 500); // 2 ms um den Gipfel ausnehmen
        double second = 0;
        double energy = 0;
        int counted = 0;
        for (int k = 0; k <= 2 * m; k++)
        {
            if (Math.Abs(k - bestK) > guard)
            {
                second = Math.Max(second, xr[k]);
                energy += xr[k] * xr[k];
                counted++;
            }
        }

        // Wie weit ragt der Gipfel über das Grundrauschen der Korrelation (zufällige Treffer: etwa 4 – 5)?
        double z = counted > 0 && energy > 0 ? peak / Math.Sqrt(energy / counted) : 0;

        double fraction = 0;
        if (bestK > 0 && bestK < 2 * m)
        {
            double a = xr[bestK - 1];
            double b = xr[bestK];
            double c = xr[bestK + 1];
            double denominator = a - (2 * b) + c;
            fraction = Math.Abs(denominator) > 1e-12 ? Math.Clamp(0.5 * (a - c) / denominator, -0.5, 0.5) : 0;
        }

        double d = m - (bestK + fraction);
        // Echte Treffer liegen weit darüber (meist > 30); dazu muss der Gipfel klar vor dem zweitbesten liegen.
        double confidence = peak > 0 ? Math.Clamp((z - 12) / 18, 0, 1) * Math.Clamp(2 * (1 - (second / peak)), 0, 1) : 0;
        return new Fine(estimate + (d / rate), z, confidence);
    }

    /// <summary>Die besten Versätze (Sekunden) aus der Korrelation der Einsätze, stärkster zuerst.</summary>
    private static List<double> CoarseCandidates(double[] reference, double[] other, int count)
    {
        var result = new List<double>();
        if (reference.Length < 8 || other.Length < 8)
        {
            return result;
        }

        Normalize(reference);
        Normalize(other);
        int n = NextPowerOfTwo(reference.Length + other.Length);
        var rr = new double[n];
        var ri = new double[n];
        var orr = new double[n];
        var oi = new double[n];
        reference.CopyTo(rr, 0);
        other.CopyTo(orr, 0);
        Fft.Transform(rr, ri);
        Fft.Transform(orr, oi);
        for (int k = 0; k < n; k++)
        {
            // R·conj(O) → c[lag] = Σ r[i]·o[i − lag]; konjugiert für die Rücktransformation
            double re = (rr[k] * orr[k]) + (ri[k] * oi[k]);
            double im = (ri[k] * orr[k]) - (rr[k] * oi[k]);
            rr[k] = re;
            ri[k] = -im;
        }

        Fft.Transform(rr, ri);

        // Mindestüberlappung: 3 s bzw. die halbe kürzere Aufnahme
        int minOverlap = Math.Min((int)(3 * FeatureRate), Math.Min(reference.Length, other.Length) / 2);
        var lags = new List<(int Lag, double Value)>();
        for (int lag = -(other.Length - 1); lag < reference.Length; lag++)
        {
            int overlap = Math.Min(reference.Length, lag + other.Length) - Math.Max(0, lag);
            if (overlap < minOverlap)
            {
                continue;
            }

            lags.Add((lag, rr[lag >= 0 ? lag : n + lag]));
        }

        // Stärkste Gipfel, mindestens 0,5 s auseinander
        int suppress = (int)(0.5 * FeatureRate);
        foreach (var (lag, value) in lags.OrderByDescending(l => l.Value))
        {
            if (value <= 0 || result.Count >= count)
            {
                break;
            }

            double seconds = lag / FeatureRate;
            if (result.All(r => Math.Abs(r - seconds) * FeatureRate > suppress))
            {
                result.Add(seconds);
            }
        }

        return result;
    }

    private static void Normalize(double[] values)
    {
        double mean = values.Average();
        double variance = values.Sum(v => (v - mean) * (v - mean)) / values.Length;
        double scale = variance > 0 ? 1 / Math.Sqrt(variance) : 0;
        for (int i = 0; i < values.Length; i++)
        {
            values[i] = (values[i] - mean) * scale;
        }
    }

    /// <summary>Spektraler Fluss (Stärke neuer Einsätze) im 10-ms-Raster.</summary>
    private static double[] Flux(MonoSource source, CancellationToken cancellationToken)
    {
        int rate = source.Rate;
        double hop = rate / FeatureRate;
        int size = NextPowerOfTwo((int)Math.Ceiling(hop * 2));
        int half = size / 2;
        var window = new double[size];
        for (int i = 0; i < size; i++)
        {
            window[i] = 0.5 - (0.5 * Math.Cos(2 * Math.PI * i / (size - 1)));
        }

        // Nur bis ca. 8 kHz – darüber unterscheiden sich Mikrofone und Datenformate (MP3) zu stark.
        int maxBin = Math.Min(half, (int)(8000.0 * size / rate));
        int frames = (int)(source.Length / hop);
        var flux = new double[frames];
        var previous = new double[maxBin + 1];
        var re = new double[size];
        var im = new double[size];
        for (int f = 0; f < frames; f++)
        {
            if ((f & 1023) == 0)
            {
                cancellationToken.ThrowIfCancellationRequested();
            }

            int start = (int)Math.Round(f * hop) - (size / 2) + (int)(hop / 2);
            for (int i = 0; i < size; i++)
            {
                re[i] = source.At(start + i) * window[i];
                im[i] = 0;
            }

            Fft.Transform(re, im);
            double sum = 0;
            for (int k = 1; k <= maxBin; k++)
            {
                double magnitude = Math.Log(1 + (100 * Math.Sqrt((re[k] * re[k]) + (im[k] * im[k]))));
                double rise = magnitude - previous[k];
                if (rise > 0)
                {
                    sum += rise;
                }

                previous[k] = magnitude;
            }

            flux[f] = sum;
        }

        // Langsame Lautstärkeänderungen herausnehmen (gleitender Mittelwert über 1 s abziehen)
        int span = (int)FeatureRate;
        var smoothed = new double[frames];
        double running = 0;
        for (int f = 0; f < frames; f++)
        {
            running += flux[f];
            if (f >= span)
            {
                running -= flux[f - span];
            }

            smoothed[f] = running / Math.Min(f + 1, span);
        }

        for (int f = 0; f < frames; f++)
        {
            int center = Math.Min(frames - 1, f + (span / 2));
            flux[f] = Math.Max(0, flux[f] - smoothed[center]);
        }

        return flux;
    }

    private static int NextPowerOfTwo(int value)
    {
        int n = 1;
        while (n < value)
        {
            n <<= 1;
        }

        return n;
    }

    /// <summary>Liest eine Aufnahme als Mono (Mittel aller Kanäle), außerhalb der Aufnahme Stille.</summary>
    private sealed class MonoSource(AudioBuffer buffer)
    {
        private readonly AudioBuffer _buffer = buffer;
        private readonly int _channels = buffer.Channels;

        public int Rate => _buffer.SampleRate;

        public int Length => _buffer.FrameCount;

        public double At(int frame)
        {
            if (frame < 0 || frame >= _buffer.FrameCount)
            {
                return 0;
            }

            var samples = _buffer.Samples;
            double sum = 0;
            int index = frame * _channels;
            for (int c = 0; c < _channels; c++)
            {
                sum += samples[index + c];
            }

            return sum / _channels;
        }

        /// <summary>Wert zur Zeit <paramref name="seconds"/> (linear zwischen den Samples).</summary>
        public double AtTime(double seconds)
        {
            double position = seconds * Rate;
            int i = (int)Math.Floor(position);
            double t = position - i;
            return t < 1e-9 ? At(i) : (At(i) * (1 - t)) + (At(i + 1) * t);
        }
    }
}
