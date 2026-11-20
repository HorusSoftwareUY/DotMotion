namespace DotMotion;

/// <summary>Elapsed-time motion with reversible activation; pausing travel never blocks a fade.</summary>
internal sealed class LightTimeline
{
    double _from = 1, _target = 1, _fadeTime = .35;
    public double Seconds { get; private set; }
    public double RotationProgress { get; private set; }
    public double PulseProgress { get; private set; }
    public double Opacity { get; private set; } = 1;
    public bool IsFading => _fadeTime < .35;
    public void SetActive(bool active, bool reducedMotion)
    {
        _from = Opacity; _target = active ? 1 : 0; _fadeTime = 0;
        if (reducedMotion) FinishFade();
    }
    public void Advance(double delta, bool animate, bool reducedMotion,
        double duration = 12, double pulseDuration = 4.8, bool rotate = true)
    {
        if (!double.IsFinite(delta) || delta < 0) return;
        if (reducedMotion) FinishFade();
        if (animate && !reducedMotion && Opacity > 0)
        {
            Seconds += delta;
            // Integra la fase: ajustar la duración en vivo no hace saltar la luz de posición.
            if (rotate && double.IsFinite(duration) && duration > 0)
                RotationProgress = (RotationProgress + delta / duration) % 1;
            if (double.IsFinite(pulseDuration) && pulseDuration > 0)
                PulseProgress = (PulseProgress + delta / pulseDuration) % 1;
        }
        if (!IsFading) return;
        _fadeTime = Math.Min(.35, _fadeTime + delta);
        double t = _fadeTime / .35;
        Opacity = _from + (_target - _from) * t * t * (3 - 2 * t);
    }
    public void FinishFade() { _fadeTime = .35; Opacity = _target; }
}
