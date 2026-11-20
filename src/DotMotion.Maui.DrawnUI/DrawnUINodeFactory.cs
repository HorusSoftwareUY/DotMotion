using System.ComponentModel;
using System.Runtime.CompilerServices;
using DrawnUi.Draw;
using DrawnUi.Controls;
using DrawnUi.Views;
using SkiaSharp;
namespace DotMotion.Rendering;

/// <summary>Decorates the supported rectangular drawn controls in their existing canvas.</summary>
public sealed partial class DrawnUINodeFactory : IDotMotionNodeFactory
{
    /// <inheritdoc />
    public bool Supports(BindableObject target)
    {
        if (target is SkiaButton or SkiaEditor || target is SkiaShape { Type: ShapeType.Rectangle })
            return true;

        // SkiaLayout is also a base for specialized controls such as toggles and tabs.
        // Include the known rectangular targets without opting those subclasses in.
        var type = target.GetType();
        return type == typeof(SkiaImage) || type == typeof(SkiaLayout) || type == typeof(ContentLayout)
            || type == typeof(SkiaGrid) || type == typeof(SkiaStack) || type == typeof(SkiaRow)
            || type == typeof(SkiaWrap) || type == typeof(SkiaLayer) || type == typeof(SkiaScroll)
            || type == typeof(SkiaCarousel) || type == typeof(SkiaWheelPicker);
    }
    /// <inheritdoc />
    public IDotMotionNode Create(BindableObject target, DotMotionNodeDraw draw)
    {
        ArgumentNullException.ThrowIfNull(draw);
        if (!Supports(target)) throw new ArgumentException("BorderBeam does not support this DrawnUI control as a direct target.", nameof(target));
        return new Node((SkiaControl)target, draw);
    }

    sealed class Node : IDotMotionNode
    {
        readonly SkiaControl _node;
        readonly DotMotionNodeDraw _draw;
        readonly ActionOverlayEffect _overlay;
        readonly SurfaceTelemetry _telemetry = new("DrawnUI / shared Canvas");
        SharedCanvasLease? _lease;
        SkiaScroll? _wheelScroller;
        bool _disposed;
        internal volatile bool WantsFrame;
        public event EventHandler? Changed;
        public event EventHandler? Destroyed;
        public Node(SkiaControl node, DotMotionNodeDraw draw)
        {
            _node = node; _draw = draw; _overlay = new ActionOverlayEffect(node, Paint);
            node.PropertyChanged += NodeChanged; node.ParentChanged += ParentChanged;
            node.BindingContextChanged += ContextChanged; node.Disposing += Disposing;
            node.PostDrawAction(() => { if (!_disposed) { node.PostAnimators.Add(_overlay); node.Repaint(); } });
            Reconcile();
        }
        public double? CornerRadius
        {
            get
            {
                object? radius = _node switch { SkiaButton b => b.CornerRadius, SkiaShape s => s.CornerRadius, _ => 0d };
                return radius is CornerRadius c ? c.TopLeft == c.TopRight && c.TopLeft == c.BottomLeft && c.TopLeft == c.BottomRight ? c.TopLeft : null
                    : radius is null ? null : Convert.ToDouble(radius);
            }
        }
        public bool IsFocused => _node is SkiaEditor { IsFocused: true } || _wheelScroller?.IsScrolling == true;
        public bool IsPressed => _node is SkiaButton { IsPressed: true };
        public bool IsVisible => !_disposed && _node.IsVisible && !_node.IsDisposed && !_node.IsDisposing && _lease?.Visible == true;
        public bool IsForeground => _lease?.Foreground == true;
        void OnUi(Action action) { if (_node.Dispatcher.IsDispatchRequired) _node.Dispatcher.Dispatch(() => { if (!_disposed) action(); }); else if (!_disposed) action(); }
        void Reconcile()
        {
            if (_node is SkiaWheelPicker wheel && !ReferenceEquals(_wheelScroller, wheel.Scroller))
            {
                DisconnectWheel();
                _wheelScroller = wheel.Scroller;
                if (_wheelScroller is not null) _wheelScroller.PropertyChanged += WheelChanged;
            }
            var canvas = _node.Superview;
            if (!ReferenceEquals(_lease?.Canvas, canvas))
            {
                _lease?.Remove(this); _lease = canvas is null ? null : SharedCanvasLease.Acquire(canvas, this);
            }
        }
        void Signal() => OnUi(() => { Reconcile(); Changed?.Invoke(this, EventArgs.Empty); });
        void NodeChanged(object? s, PropertyChangedEventArgs e)
        {
            if (e.PropertyName is "IsFocused" or "IsPressed" or "IsVisible" or "IsDisabled" or "CornerRadius" or "Type" or "Superview") Signal();
        }
        void WheelChanged(object? s, PropertyChangedEventArgs e)
        {
            if (e.PropertyName == nameof(SkiaScroll.IsScrolling)) Signal();
        }
        void DisconnectWheel()
        {
            if (_wheelScroller is not null) _wheelScroller.PropertyChanged -= WheelChanged;
            _wheelScroller = null;
        }
        void ParentChanged(object? s, IDrawnBase parent) => Signal();
        void ContextChanged(object? s, EventArgs e) => OnUi(() => { if (_node is SkiaEditor editor) editor.IsFocused = false; Signal(); });
        void Disposing(object? s, EventArgs e) => OnUi(() => { Destroyed?.Invoke(this, EventArgs.Empty); Dispose(); });
        internal void HostChanged() => Signal();
        bool Paint(DrawingContext context, IDrawnBase control)
        {
            if (_disposed || _lease?.Foreground != true) { WantsFrame = false; return false; }
            // DrawnUI creates the wheel's child on its first layout.
            if (_node is SkiaWheelPicker wheel && !ReferenceEquals(_wheelScroller, wheel.Scroller)) Signal();
            var rect = _node.DrawingRect;
            if (rect.Width <= 0 || rect.Height <= 0 || context.Scale <= 0) { WantsFrame = false; return false; }
            int saved = context.Context.Canvas.Save();
            try
            {
                context.Context.Canvas.Translate(rect.Left, rect.Top);
                WantsFrame = _draw(context.Context.Canvas, rect.Width, rect.Height, context.Scale);
                _telemetry.Record(context.Context.Surface, rect.Width, rect.Height, context.Scale);
            }
            finally { context.Context.Canvas.RestoreToCount(saved); }
            if (WantsFrame) _lease?.Wake();
            return WantsFrame;
        }
        public void RequestFrame() => OnUi(() => { Reconcile(); WantsFrame = true; _node.Repaint(); _lease?.Wake(); });
        public SurfaceSnapshot Snapshot() => _telemetry.Snapshot();
        public void Dispose()
        {
            if (_disposed) return; _disposed = true; WantsFrame = false;
            _node.PropertyChanged -= NodeChanged; _node.ParentChanged -= ParentChanged;
            _node.BindingContextChanged -= ContextChanged; _node.Disposing -= Disposing;
            DisconnectWheel();
            _lease?.Remove(this); _lease = null;
            _node.PostDrawAction(() => { _node.PostAnimators.Remove(_overlay); _overlay.Dispose(); if (!_node.IsDisposed && !_node.IsDisposing) _node.Repaint(); });
        }
    }

    // One lease per EXISTING canvas. Never replace the consumer's canvas, handler,
    // rendering mode or cache. Its normal DrawnUI loop remains installed.
    sealed partial class SharedCanvasLease
    {
        static readonly ConditionalWeakTable<DrawnView, SharedCanvasLease> Leases = new();
        readonly HashSet<Node> _nodes = [];
        internal readonly DrawnView Canvas;
        Window? _window; Page? _page;
        bool _stopped, _pageVisible = true, _released;
        internal bool Visible => Canvas.IsLoaded && Canvas.IsVisible && !Canvas.IsDisposed && !Canvas.IsDisposing;
        internal bool Foreground => !_released && !_stopped && _pageVisible && Visible;
        SharedCanvasLease(DrawnView canvas)
        {
            Canvas = canvas;
            canvas.Loaded += Loaded; canvas.Unloaded += Unloaded; canvas.ParentChanged += ParentChanged;
            Wire();
        }
        internal static SharedCanvasLease Acquire(DrawnView canvas, Node node)
        {
            var lease = Leases.GetValue(canvas, c => new SharedCanvasLease(c)); lease._nodes.Add(node); return lease;
        }
        void Wire()
        {
            Unwire();
            _window = Canvas.Window;
            if (_window is not null) { _window.Stopped += Stopped; _window.Resumed += Resumed; _window.Activated += Resumed; }
            Element? ancestor = Canvas.Parent;
            while (ancestor is not null && ancestor is not Page) ancestor = ancestor.Parent;
            _page = ancestor as Page;
            if (_page is not null) { _page.Appearing += Appearing; _page.Disappearing += Disappearing; }
        }
        void Unwire()
        {
            if (_window is not null) { _window.Stopped -= Stopped; _window.Resumed -= Resumed; _window.Activated -= Resumed; _window = null; }
            if (_page is not null) { _page.Appearing -= Appearing; _page.Disappearing -= Disappearing; _page = null; }
        }
        void Notify() { foreach (var node in _nodes.ToArray()) node.HostChanged(); Wake(); }
        void Loaded(object? s, EventArgs e) { Wire(); _pageVisible = true; Notify(); }
        void Unloaded(object? s, EventArgs e) { _pageVisible = false; Unwire(); Notify(); }
        void ParentChanged(object? s, EventArgs e) { Wire(); Notify(); }
        void Stopped(object? s, EventArgs e) { _stopped = true; Notify(); }
        void Resumed(object? s, EventArgs e) { _stopped = false; Notify(); }
        void Appearing(object? s, EventArgs e) { _pageVisible = true; Notify(); }
        void Disappearing(object? s, EventArgs e) { _pageVisible = false; Notify(); }
        internal void Remove(Node node)
        {
            _nodes.Remove(node);
            if (_nodes.Count != 0) return;
            _released = true; StopClock(); Unwire();
            Canvas.Loaded -= Loaded; Canvas.Unloaded -= Unloaded; Canvas.ParentChanged -= ParentChanged;
            Leases.Remove(Canvas);
        }
#if IOS
        int _wakePending;
#endif
        internal void Wake()
        {
#if IOS
            if (Canvas.Dispatcher.IsDispatchRequired)
            {
                if (Interlocked.Exchange(ref _wakePending, 1) == 0)
                    Canvas.Dispatcher.Dispatch(() => { Interlocked.Exchange(ref _wakePending, 0); Wake(); });
                return;
            }
            if (!_released) WakeClock();
#endif
        }
        partial void WakeClock();
        partial void StopClock();
    }
}
