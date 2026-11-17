#if IOS
using Foundation;
using CoreGraphics;
using UIKit;

namespace DotMotion;

public sealed partial class BorderBeam
{
    UIView? _cardView;
    CardPressObserver? _cardPress;
    TapGestureRecognizer? _cardTap;
    CGRect _cardWindowBounds;

    partial void ConnectCardTouch()
    {
        if (Handler?.PlatformView is not UIView view) return;
        _cardView = view;
        _cardTap = new TapGestureRecognizer();
        _cardTap.Tapped += CardTapped;
        GestureRecognizers.Add(_cardTap);
        _cardPress = new CardPressObserver(this)
        {
            CancelsTouchesInView = false, DelaysTouchesBegan = false, DelaysTouchesEnded = false,
            ShouldRecognizeSimultaneously = (_, _) => true,
            ShouldReceiveTouch = (_, touch) =>
            {
                // Only this observer can arm a physical tap. Nested controls never arm the card.
                for (var child = touch.View; child is not null && child != view; child = child.Superview)
                    if (child is UIControl || child is UIScrollView || child.GestureRecognizers?.Any(g => g.Enabled) == true) return false;
                return CanPressCard;
            },
        };
        view.AddGestureRecognizer(_cardPress);
    }
    void CardTapped(object? sender, TappedEventArgs e)
    {
        // MAUI can raise semantic activation without a pointer position. Keep that path
        // separate from the physical sequence, which must have started in this card.
        if (e.GetPosition(this) is not { } point) { ExecuteCardAction(); return; }
        if (_cardView is not { } view) return;
        var windowPoint = view.ConvertPointToView(new CGPoint(point.X, point.Y), null);
        ReleaseCardPress(windowPoint.X - _cardWindowBounds.X, windowPoint.Y - _cardWindowBounds.Y,
            _cardWindowBounds.Width, _cardWindowBounds.Height, 10);
        ExecuteCard();
    }
    partial void DisconnectCardTouch()
    {
        _cardSession.Cancel();
        if (_cardTap is not null)
        {
            _cardTap.Tapped -= CardTapped; GestureRecognizers.Remove(_cardTap); _cardTap = null;
        }
        if (_cardPress is not null)
        {
            _cardView?.RemoveGestureRecognizer(_cardPress); _cardPress.Dispose(); _cardPress = null;
        }
        _cardView = null;
    }

    // Observes the sequence without taking ownership from scrolling or nested native controls.
    sealed class CardPressObserver(BorderBeam owner) : UIGestureRecognizer
    {
        public override bool CanPreventGestureRecognizer(UIGestureRecognizer other) => false;
        public override bool CanBePreventedByGestureRecognizer(UIGestureRecognizer other) => false;
        public override void TouchesBegan(NSSet touches, UIEvent evt)
        {
            base.TouchesBegan(touches, evt);
            if (touches.Count != 1 || NumberOfTouches > 1) { owner.ResetPress(); return; }
            if (touches.AnyObject is UITouch touch)
            {
                if (owner._cardView is not { } view) return;
                owner._cardWindowBounds = view.ConvertRectToView(view.Bounds, null);
                var p = touch.LocationInView(null);
                owner.BeginCardPress(p.X - owner._cardWindowBounds.X, p.Y - owner._cardWindowBounds.Y);
            }
        }
        public override void TouchesMoved(NSSet touches, UIEvent evt)
        {
            base.TouchesMoved(touches, evt);
            if (touches.AnyObject is UITouch touch && owner._cardView is { } view)
            {
                var p = touch.LocationInView(null);
                owner.MoveCardPress(p.X - owner._cardWindowBounds.X, p.Y - owner._cardWindowBounds.Y, owner._cardWindowBounds.Width, owner._cardWindowBounds.Height, 10);
            }
        }
        public override void TouchesEnded(NSSet touches, UIEvent evt)
        {
            base.TouchesEnded(touches, evt);
            if (touches.AnyObject is UITouch touch && owner._cardView is { } view)
            {
                var p = touch.LocationInView(null);
                owner.ReleaseCardPress(p.X - owner._cardWindowBounds.X, p.Y - owner._cardWindowBounds.Y, owner._cardWindowBounds.Width, owner._cardWindowBounds.Height, 10);
            }
            State = UIGestureRecognizerState.Failed;
        }
        public override void TouchesCancelled(NSSet touches, UIEvent evt)
        {
            base.TouchesCancelled(touches, evt); owner.ResetPress(); State = UIGestureRecognizerState.Failed;
        }
    }
}
#endif
