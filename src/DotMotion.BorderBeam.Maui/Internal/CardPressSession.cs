namespace DotMotion;

/// <summary>One pointer sequence. Cancellation is irreversible until the next down event.</summary>
internal sealed class CardPressSession
{
    enum Phase { Idle, Pressing, Released }
    Phase _phase;
    double _x, _y;
    public bool IsPressing => _phase == Phase.Pressing;
    public void Begin(double x, double y, bool allowed)
    {
        _x = x; _y = y; _phase = allowed ? Phase.Pressing : Phase.Idle;
    }
    public void Move(double x, double y, double width, double height, double slop)
    {
        if (x < 0 || y < 0 || x >= width || y >= height || Math.Abs(x - _x) > slop || Math.Abs(y - _y) > slop) Cancel();
    }
    public void Release(double x, double y, double width, double height, double slop)
    {
        Move(x, y, width, height, slop);
        if (IsPressing) _phase = Phase.Released;
    }
    public void Cancel() => _phase = Phase.Idle;
    public bool TryActivate()
    {
        bool activate = _phase == Phase.Released;
        Cancel();
        return activate;
    }
}
