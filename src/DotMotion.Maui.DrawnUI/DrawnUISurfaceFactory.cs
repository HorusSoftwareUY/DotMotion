using DrawnUi.Draw;
using DrawnUi.Views;
using DrawnUi;
using System.Runtime.CompilerServices;
using System.Collections.Concurrent;

namespace DotMotion.Rendering;

/// <summary>Hosts a drawing in a real DrawnUI Canvas and SkiaControl.</summary>
public sealed class DrawnUISurfaceFactory : IDotMotionSurfaceFactory
{
    /// <inheritdoc />
    public IDotMotionSurface Create(IDotMotionDrawing drawing)
    {
        ArgumentNullException.ThrowIfNull(drawing);
        return new DrawnDrawingSurface(drawing);
    }
}

internal sealed partial class DrawnDrawingSurface : IDotMotionSurface
{
    readonly UiNotificationCanvas _canvas;
    readonly DrawingNode _node;
    readonly SurfaceTelemetry _telemetry = new("DrawnUI");
    bool _disposed;

    public DrawnDrawingSurface(IDotMotionDrawing drawing)
    {
        _node = new DrawingNode(drawing, _telemetry)
        {
            HorizontalOptions = LayoutOptions.Fill, VerticalOptions = LayoutOptions.Fill,
            UseCache = SkiaCacheType.None,
        };
        _canvas = new UiNotificationCanvas
        {
            InputTransparent = true, Gestures = GesturesMode.Disabled,
            RenderingMode = RenderingModeType.Accelerated, UpdateMode = UpdateModeType.Dynamic,
            BackgroundColor = Colors.Transparent,
            HorizontalOptions = LayoutOptions.Fill, VerticalOptions = LayoutOptions.Fill,
            Content = _node,
        };
    }

    public View View => _canvas;
    public SurfaceSnapshot Snapshot() => _telemetry.Snapshot();
    public void RequestFrame() { if (!_disposed) _node.Repaint(); }
    public void Dispose()
    {
        if (_disposed) return;
        _disposed = true;
        _canvas.StopNotifications();
        _canvas.Handler?.DisconnectHandler();
        _canvas.Dispose();
    }

    // DrawnView emits CLR notifications (for example IsDirty) from drawing threads.
    // Canvas is also a MAUI ContentView: forwarding those notifications concurrently
    // can corrupt MAUI 10's shared ContentView property-mapper cache. Only this
    // connector's private canvases use this bridge; drawing stays on the GPU thread.
    internal sealed partial class UiNotificationCanvas : DrawnUi.Views.Canvas
    {
        readonly ConcurrentDictionary<string, byte> _pending = new();
        int _scheduled;
        volatile bool _stopped;
        public void StopNotifications() { _stopped = true; _pending.Clear(); StopDisplayClock(); }

        partial void WakeDisplayClock();
        partial void StopDisplayClock();

        protected override void OnPropertyChanged([CallerMemberName] string? propertyName = null)
        {
            if (_stopped) return;
            // IsDirty is DrawnUI's internal CLR redraw flag, not a MAUI view property.
            // Its value is already updated before this callback. Our private canvas
            // has no public bindings to that flag, and neither Canvas nor DrawnView
            // performs layout work for this notification (DrawnUi.Maui 1.10.7.9).
            // Suppress only the notice: keep dirty-state changes and GPU drawing.
            // All other notifications still use the UI bridge below to protect the
            // shared MAUI property mapper from drawing-thread notifications.
            if (propertyName == nameof(IsDirty)) { if (IsDirty) WakeDisplayClock(); return; }
            if (!Dispatcher.IsDispatchRequired)
            {
                base.OnPropertyChanged(propertyName);
                return;
            }
            // Base constructors can call this override before our field initializers.
            // Construction is on the UI thread; this branch handles later draw events.
            if (_pending is null) return;
            _pending.TryAdd(propertyName ?? string.Empty, 0);
            if (Interlocked.Exchange(ref _scheduled, 1) == 0) Dispatcher.Dispatch(Drain);
        }
        void Drain()
        {
            Interlocked.Exchange(ref _scheduled, 0);
            if (_stopped) return;
            foreach (var name in _pending.Keys)
                if (_pending.TryRemove(name, out _)) base.OnPropertyChanged(name.Length == 0 ? null : name);
        }
    }

    sealed class DrawingNode(IDotMotionDrawing drawing, SurfaceTelemetry telemetry) : SkiaControl
    {
        protected override void Paint(DrawingContext context)
        {
            var canvas = context.Context.Canvas;
            var rect = context.Destination;
            canvas.Save();
            try
            {
                canvas.Translate(rect.Left, rect.Top);
                drawing.Draw(canvas, rect.Width, rect.Height, context.Scale);
                telemetry.Record(context.Context.Surface, rect.Width, rect.Height, context.Scale);
            }
            finally { canvas.Restore(); }
        }
    }
}
