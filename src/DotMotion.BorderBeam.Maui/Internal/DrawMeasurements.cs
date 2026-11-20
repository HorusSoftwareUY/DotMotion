namespace DotMotion;

internal sealed record DrawSnapshot(int Calls, double MeanMilliseconds, double P95Milliseconds, double CpuDrawMilliseconds);

/// <summary>Measures CPU time inside the shared draw callback, not presentation FPS or GPU execution.</summary>
internal sealed class DrawMeasurements
{
    readonly object _gate = new();
    readonly List<double> _samples = [];
    public void Record(double milliseconds)
    {
        if (!double.IsFinite(milliseconds) || milliseconds < 0) return;
        lock (_gate) { if (_samples.Count < 12000) _samples.Add(milliseconds); }
    }
    public void Clear() { lock (_gate) _samples.Clear(); }
    public DrawSnapshot Snapshot()
    {
        return Summarize(Samples());
    }
    public double[] Samples() { lock (_gate) return _samples.ToArray(); }
    public static DrawSnapshot Summarize(double[] samples)
    {
        if (samples.Length == 0) return new(0, 0, 0, 0);
        double sum = samples.Sum(); Array.Sort(samples);
        return new(samples.Length, sum / samples.Length, samples[(int)Math.Ceiling(samples.Length * .95) - 1], sum);
    }
}
