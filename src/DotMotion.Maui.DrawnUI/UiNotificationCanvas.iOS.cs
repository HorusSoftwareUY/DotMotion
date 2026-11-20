#if IOS
using CoreAnimation;
using Foundation;

namespace DotMotion.Rendering;

internal sealed partial class DrawnDrawingSurface
{
    internal sealed partial class UiNotificationCanvas
    {
        CADisplayLink? _displayClock;
        bool _clockReady;
        int _wakeScheduled;

        // DrawnUI 1.10.7.9 exposes this virtual hook. Replace the loop only for
        // DotMotion's private canvas: no reflection, shared-clock changes or patch
        // to the installed DrawnUI assembly. Common includes UIKit scroll tracking.
        public override void SetupRenderingLoop()
        {
            _clockReady = true;
            WakeDisplayClock();
        }

        public override void Update()
        {
            base.Update();
            WakeDisplayClock();
        }

        partial void WakeDisplayClock()
        {
            if (_stopped || !_clockReady) return;
            if (Dispatcher.IsDispatchRequired)
            {
                if (Interlocked.Exchange(ref _wakeScheduled, 1) == 0)
                    Dispatcher.Dispatch(() => { Interlocked.Exchange(ref _wakeScheduled, 0); WakeDisplayClock(); });
                return;
            }
            if (_displayClock is null)
            {
                _displayClock = CADisplayLink.Create(DisplayFrame);
                _displayClock.PreferredFrameRateRange = new CAFrameRateRange { Minimum = 60, Maximum = 60, Preferred = 60 };
                _displayClock.AddToRunLoop(NSRunLoop.Main, NSRunLoopMode.Common);
            }
            _displayClock.Paused = false;
        }

        void DisplayFrame()
        {
            if (_stopped || IsDisposed || IsDisposing)
            {
                StopDisplayClock();
                return;
            }
            // Preserve DrawnUI's public visibility, dirty and in-flight draw guards.
            // A paused/disabled effect does not keep an idle display link ticking.
            if (NeedCheckParentVisibility) CheckElementVisibility(this);
            if (CheckCanDraw() && CanDraw) CanvasView.Update();
            if (!IsDirty || !CanDraw || !DrawnUi.Draw.Super.EnableRendering)
                if (_displayClock is not null) _displayClock.Paused = true;
        }

        partial void StopDisplayClock()
        {
            _clockReady = false;
            if (Dispatcher.IsDispatchRequired) { Dispatcher.Dispatch(StopDisplayClock); return; }
            _displayClock?.Invalidate();
            _displayClock?.Dispose();
            _displayClock = null;
        }

        protected override void DisposePlatform()
        {
            StopDisplayClock();
            base.DisposePlatform();
        }
    }
}
#endif
