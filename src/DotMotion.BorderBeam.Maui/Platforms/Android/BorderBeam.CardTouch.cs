#if ANDROID
using Android.Views;

namespace DotMotion;

public sealed partial class BorderBeam
{
    Android.Views.View? _cardView;
    bool _wasClickable;
    double _cardOriginX, _cardOriginY, _cardWidth, _cardHeight;
    double CardTouchSlop => 10 * (_cardView?.Resources?.DisplayMetrics?.Density ?? 1);

    partial void ConnectCardTouch()
    {
        if (Handler?.PlatformView is not Android.Views.View view) return;
        _cardView = view; _wasClickable = view.Clickable;
        view.Clickable = true;
        view.Touch += CardTouch;
        view.Click += CardClick;
    }
    void CardTouch(object? sender, Android.Views.View.TouchEventArgs e)
    {
        if (e.Event is not { } touch || _cardView is null) return;
        switch (touch.ActionMasked)
        {
            case MotionEventActions.Down:
                // Freeze the visible bounds before press feedback scales the wrapper.
                // Raw screen coordinates do not move when our own Scale animates.
                using (var bounds = new Android.Graphics.Rect())
                {
                    if (!_cardView.GetGlobalVisibleRect(bounds)) { ResetPress(); break; }
                    int[] root = new int[2]; _cardView.RootView!.GetLocationOnScreen(root);
                    _cardOriginX = bounds.Left + root[0]; _cardOriginY = bounds.Top + root[1];
                    _cardWidth = bounds.Width(); _cardHeight = bounds.Height();
                }
                BeginCardPress(touch.RawX - _cardOriginX, touch.RawY - _cardOriginY);
                break;
            case MotionEventActions.Move:
                MoveCardPress(touch.RawX - _cardOriginX, touch.RawY - _cardOriginY, _cardWidth, _cardHeight, CardTouchSlop);
                break;
            case MotionEventActions.Up:
                ReleaseCardPress(touch.RawX - _cardOriginX, touch.RawY - _cardOriginY, _cardWidth, _cardHeight, CardTouchSlop);
                if (_cardSession.TryActivate()) _cardView.PerformClick();
                break;
            case MotionEventActions.PointerDown:
            case MotionEventActions.Cancel:
                ResetPress();
                break;
        }
        // Own the card's pointer sequence so Android does not generate a second click.
        // Child hit testing still belongs to native controls; parent scrolling sends Cancel.
        e.Handled = true;
    }
    // PerformClick is also Android's non-pointer activation path. Keep it independent
    // from the touch gate; only an eligible up event calls it from our pointer path.
    void CardClick(object? sender, EventArgs e) => ExecuteCardAction();
    partial void DisconnectCardTouch()
    {
        _cardSession.Cancel();
        if (_cardView is not null)
        {
            _cardView.Touch -= CardTouch; _cardView.Click -= CardClick;
            _cardView.Clickable = _wasClickable; _cardView = null;
        }
    }
}
#endif
