using MusicWorker.Core.Audio;

namespace MusicWorker.Core.Dsp;

/// <summary>
/// Spielt einen Bereich eines Puffers <b>live</b> langsamer/schneller und/oder höher/tiefer ab – für den Übungsmodus.
/// Tempo ändern ohne Tonhöhe: WSOLA direkt auf dem (unveränderlichen) Puffer, Stück für Stück während der Wiedergabe.
/// Tonhöhe ändern: zusätzlich gestreckt und anschließend mit dem Tonhöhen-Faktor neu abgetastet.
/// Der Puffer wird pro Ausgabe-Frame um <see cref="Tempo"/> Frames weitergelesen – unabhängig von der Tonhöhe.
/// Thread-sicher für <see cref="Seek"/> und <see cref="Loop"/> aus einem anderen Thread.
/// </summary>
public sealed class PracticeReader
{
    private const double FrameSeconds = 0.05;
    private const double ToleranceSeconds = 0.0125;

    private readonly AudioBuffer _buffer;
    private readonly int _channels;
    private readonly int _frameLength;
    private readonly int _hop;
    private readonly int _tolerance;
    private readonly float[] _window;
    private readonly double _stretchSpeed; // Puffer-Frames je gestreckter Frame
    private readonly double _pitchRatio;   // gestreckte Frames je Ausgabe-Frame
    private readonly object _gate = new();

    private int _endFrame;
    private int _loopStartFrame;
    private bool _loop;

    // WSOLA-Zustand
    private double _nominal;
    private int _previousStart;
    private bool _fresh;
    private bool _first;
    private bool _sourceDone;
    private int _flushHops;
    private readonly float[] _accumulator;

    // Gestreckter Zwischenstrom (FIFO) und Leseposition darin
    private float[] _fifo;
    private int _fifoFrames;
    private double _readPosition;

    public PracticeReader(AudioBuffer buffer, int startFrame, int endFrame, double tempo, double semitones,
        bool loop = false, int? loopStartFrame = null)
    {
        ArgumentNullException.ThrowIfNull(buffer);
        _buffer = buffer;
        _channels = buffer.Channels;
        Tempo = Math.Clamp(tempo, 0.25, 2);
        Semitones = Math.Clamp(semitones, -12, 12);
        _pitchRatio = Math.Pow(2, Semitones / 12);
        _stretchSpeed = Tempo / _pitchRatio;

        _frameLength = Math.Max(16, (int)(buffer.SampleRate * FrameSeconds) & ~1);
        _hop = _frameLength / 2;
        _tolerance = Math.Max(1, (int)(buffer.SampleRate * ToleranceSeconds));
        _window = new float[_frameLength];
        for (int i = 0; i < _frameLength; i++)
        {
            _window[i] = (float)(0.5 - 0.5 * Math.Cos(2 * Math.PI * i / _frameLength));
        }

        _accumulator = new float[_frameLength * _channels];
        _fifo = new float[_frameLength * 4 * _channels];

        int start = Math.Clamp(startFrame, 0, buffer.FrameCount);
        _endFrame = Math.Clamp(endFrame, start, buffer.FrameCount);
        _loopStartFrame = Math.Clamp(loopStartFrame ?? start, 0, _endFrame);
        _loop = loop && _endFrame > _loopStartFrame;
        Reset(start, first: true);
    }

    /// <summary>Wiedergabe-Geschwindigkeit (0,25 – 2; 1 = Original).</summary>
    public double Tempo { get; }

    /// <summary>Tonhöhe in Halbtönen (-12 … +12).</summary>
    public double Semitones { get; }

    public int EndFrame { get { lock (_gate) { return _endFrame; } } }

    public int LoopStartFrame { get { lock (_gate) { return _loopStartFrame; } } }

    public bool Loop
    {
        get { lock (_gate) { return _loop; } }
        set { lock (_gate) { _loop = value && _endFrame > _loopStartFrame; } }
    }

    /// <summary>Springt an <paramref name="frame"/>. Außerhalb des Bereichs geht es bis zum Dateiende weiter.</summary>
    public void Seek(int frame)
    {
        lock (_gate)
        {
            frame = Math.Clamp(frame, 0, _buffer.FrameCount);
            if (frame < _loopStartFrame || frame >= _endFrame)
            {
                _loopStartFrame = 0;
                _endFrame = _buffer.FrameCount;
            }

            Reset(frame, first: false);
        }
    }

    /// <summary>Füllt <paramref name="destination"/> (verschachtelt); liefert die Anzahl geschriebener Samples (0 = Ende).</summary>
    public int Read(Span<float> destination)
    {
        lock (_gate)
        {
            int frames = destination.Length / _channels;
            int written = 0;
            for (int f = 0; f < frames; f++)
            {
                int index = (int)_readPosition;
                while (index + 1 >= _fifoFrames)
                {
                    if (!GenerateHop())
                    {
                        break;
                    }
                }

                if (index + 1 >= _fifoFrames)
                {
                    break; // zu Ende
                }

                float t = (float)(_readPosition - index);
                int a = index * _channels;
                int b = a + _channels;
                for (int c = 0; c < _channels; c++)
                {
                    destination[written + c] = _fifo[a + c] + ((_fifo[b + c] - _fifo[a + c]) * t);
                }

                written += _channels;
                _readPosition += _pitchRatio;
            }

            // Verbrauchtes vorne abschneiden
            int consumed = Math.Min((int)_readPosition, _fifoFrames);
            if (consumed > 0)
            {
                Array.Copy(_fifo, consumed * _channels, _fifo, 0, (_fifoFrames - consumed) * _channels);
                _fifoFrames -= consumed;
                _readPosition -= consumed;
            }

            return written;
        }
    }

    private void Reset(int frame, bool first)
    {
        _nominal = frame;
        _previousStart = frame;
        _fresh = true;
        _first = first;
        _sourceDone = false;
        _flushHops = 0;
        Array.Clear(_accumulator);
        _fifoFrames = 0;
        _readPosition = 0;
    }

    /// <summary>Berechnet das nächste WSOLA-Stück und hängt <c>_hop</c> fertige Frames an den Zwischenstrom.</summary>
    private bool GenerateHop()
    {
        if (_sourceDone)
        {
            if (_flushHops <= 0)
            {
                return false;
            }

            _flushHops--;
        }
        else
        {
            int start = _fresh ? (int)Math.Round(_nominal) : FindBestStart(_previousStart + _hop, (int)Math.Round(_nominal));
            int end = _endFrame;
            var source = _buffer.Samples;
            for (int i = 0; i < _frameLength; i++)
            {
                int frame = start + i;
                if (frame >= end)
                {
                    break;
                }

                float w = _first && i < _hop ? 1f : _window[i];
                int s = frame * _channels;
                int o = i * _channels;
                for (int c = 0; c < _channels; c++)
                {
                    _accumulator[o + c] += source[s + c] * w;
                }
            }

            _previousStart = start;
            _fresh = false;
            _first = false;
            _nominal += _hop * _stretchSpeed;
            if (_nominal >= end)
            {
                if (_loop)
                {
                    double cycle = end - _loopStartFrame;
                    _nominal = _loopStartFrame + ((_nominal - end) % cycle);
                    _fresh = true; // neues Stück ohne Ähnlichkeitssuche – die Fenster blenden über
                }
                else
                {
                    _sourceDone = true;
                    _flushHops = 1; // Rest des letzten Fensters noch ausgeben
                }
            }
        }

        // _hop fertige Frames in den Zwischenstrom, Akkumulator nachrücken
        EnsureFifoCapacity(_fifoFrames + _hop);
        Array.Copy(_accumulator, 0, _fifo, _fifoFrames * _channels, _hop * _channels);
        _fifoFrames += _hop;
        Array.Copy(_accumulator, _hop * _channels, _accumulator, 0, (_frameLength - _hop) * _channels);
        Array.Clear(_accumulator, (_frameLength - _hop) * _channels, _hop * _channels);
        return true;
    }

    private void EnsureFifoCapacity(int frames)
    {
        if (frames * _channels > _fifo.Length)
        {
            Array.Resize(ref _fifo, Math.Max(frames * _channels, _fifo.Length * 2));
        }
    }

    private int FindBestStart(int natural, int nominal)
    {
        int maxStart = Math.Max(0, _endFrame - _hop);
        int low = Math.Clamp(nominal - _tolerance, 0, maxStart);
        int high = Math.Clamp(nominal + _tolerance, 0, maxStart);
        if (natural < 0 || natural > maxStart || high <= low)
        {
            return Math.Clamp(nominal, low, high);
        }

        int best = Math.Clamp(nominal, low, high);
        double bestScore = double.NegativeInfinity;
        for (int candidate = low; candidate <= high; candidate += 4)
        {
            double score = Similarity(natural, candidate, 4);
            if (score > bestScore)
            {
                (bestScore, best) = (score, candidate);
            }
        }

        int fineLow = Math.Max(low, best - 3);
        int fineHigh = Math.Min(high, best + 3);
        bestScore = double.NegativeInfinity;
        for (int candidate = fineLow; candidate <= fineHigh; candidate++)
        {
            double score = Similarity(natural, candidate, 1);
            if (score > bestScore)
            {
                (bestScore, best) = (score, candidate);
            }
        }

        return best;
    }

    private double Similarity(int a, int b, int stride)
    {
        var s = _buffer.Samples;
        double dot = 0;
        double energy = 1e-9;
        int length = Math.Min(_hop, Math.Min(_buffer.FrameCount - a, _buffer.FrameCount - b));
        for (int i = 0; i < length; i += stride)
        {
            float x = 0, y = 0;
            int ia = (a + i) * _channels;
            int ib = (b + i) * _channels;
            for (int c = 0; c < _channels; c++)
            {
                x += s[ia + c];
                y += s[ib + c];
            }

            dot += x * y;
            energy += y * y;
        }

        return dot / Math.Sqrt(energy);
    }
}
