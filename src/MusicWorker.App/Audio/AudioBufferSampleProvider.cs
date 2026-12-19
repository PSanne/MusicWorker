using MusicWorker.Core.Audio;
using MusicWorker.Core.Dsp;
using NAudio.Wave;

namespace MusicWorker.App.Audio;

/// <summary>
/// Liefert die Samples eines <see cref="AudioBuffer"/> an NAudio – für Wiedergabe und Export.
/// Da der Puffer unveränderlich ist, kann die Wiedergabe gefahrlos in einem anderen Thread lesen.
/// Mit <see cref="Seek"/> lässt sich während der Wiedergabe an eine andere Stelle springen.
/// </summary>
internal sealed class AudioBufferSampleProvider : ISeekableSampleProvider
{
    private readonly AudioBuffer _buffer;
    private bool _loop;
    private int _loopStartFrame;
    private int _startFrame;
    private int _endFrame;
    private int _positionFrame;

    /// <param name="buffer">Das Audio.</param>
    /// <param name="startFrame">Ab hier wird gespielt.</param>
    /// <param name="endFrame">Bis hier wird gespielt.</param>
    /// <param name="loop">Am Ende wieder bei <paramref name="loopStartFrame"/> beginnen.</param>
    /// <param name="loopStartFrame">Rücksprungpunkt der Schleife (Standard: <paramref name="startFrame"/>).</param>
    public AudioBufferSampleProvider(AudioBuffer buffer, int startFrame, int endFrame, bool loop = false, int? loopStartFrame = null)
    {
        _buffer = buffer;
        _startFrame = Math.Clamp(startFrame, 0, buffer.FrameCount);
        _endFrame = Math.Clamp(endFrame, _startFrame, buffer.FrameCount);
        _positionFrame = _startFrame;
        _loopStartFrame = Math.Clamp(loopStartFrame ?? _startFrame, 0, _endFrame);
        _loop = loop && _endFrame > _loopStartFrame;
        WaveFormat = WaveFormat.CreateIeeeFloatWaveFormat(buffer.SampleRate, buffer.Channels);
    }

    public WaveFormat WaveFormat { get; }

    public int EndFrame => Volatile.Read(ref _endFrame);

    public int LoopStartFrame => Volatile.Read(ref _loopStartFrame);

    /// <summary>Schleife während der Wiedergabe ein-/ausschalten.</summary>
    public bool Loop
    {
        get => Volatile.Read(ref _loop);
        set => Volatile.Write(ref _loop, value && EndFrame > LoopStartFrame);
    }

    /// <summary>
    /// Springt an <paramref name="frame"/> (thread-sicher). Liegt die Stelle außerhalb des
    /// abgespielten Bereichs, wird ab dort bis zum Ende der Datei weitergespielt.
    /// </summary>
    public void Seek(int frame)
    {
        frame = Math.Clamp(frame, 0, _buffer.FrameCount);
        if (frame < Volatile.Read(ref _startFrame) || frame >= Volatile.Read(ref _endFrame))
        {
            Volatile.Write(ref _startFrame, 0);
            Volatile.Write(ref _loopStartFrame, 0);
            Volatile.Write(ref _endFrame, _buffer.FrameCount);
        }

        Volatile.Write(ref _positionFrame, frame);
    }

    public int Read(float[] buffer, int offset, int count)
    {
        int channels = _buffer.Channels;
        int written = 0;
        int original = Volatile.Read(ref _positionFrame);
        int position = original;
        int end = Volatile.Read(ref _endFrame);

        while (written < count)
        {
            if (position >= end)
            {
                if (!Loop)
                {
                    break;
                }

                position = Volatile.Read(ref _loopStartFrame); // Schleife: wieder von vorn
            }

            int frames = Math.Min(end - position, (count - written) / channels);
            if (frames <= 0)
            {
                break;
            }

            _buffer.Samples.Slice(position * channels, frames * channels)
                .CopyTo(buffer.AsSpan(offset + written, frames * channels));
            position += frames;
            written += frames * channels;
        }

        // Nur fortschreiben, wenn nicht inzwischen gesprungen wurde – sonst ginge der Sprung verloren.
        Interlocked.CompareExchange(ref _positionFrame, position, original);
        return written;
    }
}

/// <summary>Abspielquelle mit Sprung und Schleife (normal oder im Übungsmodus).</summary>
internal interface ISeekableSampleProvider : ISampleProvider
{
    int EndFrame { get; }

    int LoopStartFrame { get; }

    bool Loop { get; set; }

    void Seek(int frame);
}

/// <summary>Übungsmodus: spielt live langsamer/schneller und höher/tiefer (siehe <see cref="PracticeReader"/>).</summary>
internal sealed class PracticeSampleProvider(PracticeReader reader, AudioBuffer buffer) : ISeekableSampleProvider
{
    public WaveFormat WaveFormat { get; } = WaveFormat.CreateIeeeFloatWaveFormat(buffer.SampleRate, buffer.Channels);

    public int EndFrame => reader.EndFrame;

    public int LoopStartFrame => reader.LoopStartFrame;

    public bool Loop
    {
        get => reader.Loop;
        set => reader.Loop = value;
    }

    public void Seek(int frame) => reader.Seek(frame);

    public int Read(float[] buffer, int offset, int count) => reader.Read(buffer.AsSpan(offset, count));
}
