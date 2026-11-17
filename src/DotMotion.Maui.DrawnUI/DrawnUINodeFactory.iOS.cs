#if IOS
using CoreAnimation;
using Foundation;
namespace DotMotion.Rendering;
public sealed partial class DrawnUINodeFactory
{
    sealed partial class SharedCanvasLease
    {
        CADisplayLink? _clock;
        partial void WakeClock()
        {
            if (!Foreground || !_nodes.Any(n => n.WantsFrame)) { if (_clock is not null) _clock.Paused = true; return; }
            if (_clock is null)
            {
                _clock = CADisplayLink.Create(Tick);
                _clock.PreferredFrameRateRange = new CAFrameRateRange { Minimum = 60, Maximum = 60, Preferred = 60 };
                _clock.AddToRunLoop(NSRunLoop.Main, NSRunLoopMode.Common);
            }
            _clock.Paused = false;
        }
        void Tick()
        {
            if (!Foreground || !_nodes.Any(n => n.WantsFrame)) { if (_clock is not null) _clock.Paused = true; return; }
            // Supplement the existing loop during UIKit tracking. Public in-flight
            // guards prevent overlapping presents; do not change DrawnUI's global clock.
            if (Canvas.NeedCheckParentVisibility) Canvas.CheckElementVisibility(Canvas);
            if (Canvas.CheckCanDraw() && Canvas.CanDraw && Canvas.IsDirty) Canvas.CanvasView?.Update();
            if (!Canvas.IsDirty || !Canvas.CanDraw) { if (_clock is not null) _clock.Paused = true; }
        }
        partial void StopClock() { _clock?.Invalidate(); _clock?.Dispose(); _clock = null; }
    }
}
#endif
