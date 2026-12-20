namespace MusicWorker.Core.Dsp;

/// <summary>
/// Tempo-Trainer für den Übungsmodus: Die Schleife beginnt langsam und wird nach jeweils <paramref name="LoopsPerStep"/>
/// Durchläufen um <paramref name="StepPercent"/> schneller – bis das Ziel erreicht ist.
/// </summary>
public sealed record SpeedTrainer(double StartPercent = 70, double StepPercent = 2, double TargetPercent = 100, int LoopsPerStep = 1)
{
    public double Start { get; } = Math.Clamp(StartPercent, 25, 200);
    public double Step { get; } = Math.Clamp(StepPercent, 0.5, 25);
    public double Target { get; } = Math.Clamp(TargetPercent, 25, 200);
    public int Loops { get; } = Math.Clamp(LoopsPerStep, 1, 20);

    /// <summary>Tempo nach <paramref name="completedLoops"/> vollständigen Durchläufen.</summary>
    public double TempoAfter(int completedLoops)
    {
        double tempo = Start + (Math.Max(0, completedLoops) / Loops * Step * Math.Sign(Target - Start));
        return Target >= Start ? Math.Min(tempo, Target) : Math.Max(tempo, Target);
    }

    public bool IsFinished(int completedLoops) => Math.Abs(TempoAfter(completedLoops) - Target) < 1e-9;

    public string Describe() =>
        $"{Start:0} % → {Target:0} %, +{Step:0.#} % alle {(Loops == 1 ? "Durchläufe" : $"{Loops} Durchläufe")}".Replace("alle Durchläufe", "pro Durchlauf");
}
