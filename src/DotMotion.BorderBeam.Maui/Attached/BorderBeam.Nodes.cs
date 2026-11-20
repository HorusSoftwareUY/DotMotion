using System.Collections.Specialized;
using System.Diagnostics;
using Microsoft.Extensions.DependencyInjection;
using DotMotion.Rendering;
using SkiaSharp;
namespace DotMotion.Effects;

public static partial class BorderBeam
{
    static readonly BindableProperty NodeSessionProperty = BindableProperty.CreateAttached("NodeSession", typeof(NodeSession), typeof(BorderBeam), null);
    internal static NodeSession? DrawnSession(BindableObject target) => target.GetValue(NodeSessionProperty) as NodeSession;
    static void ChangeNode(BindableObject target)
    {
        void Apply()
        {
            var session = DrawnSession(target);
            if (!GetIsEnabled(target)) { session?.Dispose(); target.ClearValue(NodeSessionProperty); return; }
            if (session is null)
            {
                var services = IPlatformApplication.Current?.Services;
                var factory = services?.GetService<IDotMotionNodeFactory>();
                if (factory is null || !factory.Supports(target))
                    throw new ArgumentException("BorderBeam requires a MAUI View or a supported DrawnUI node registered with UseDotMotionDrawnUI(). See the DrawnUI compatibility guide for supported direct targets.");
                session = new NodeSession(target, factory);
                target.SetValue(NodeSessionProperty, session);
            }
            session.Refresh();
        }
        if (target.Dispatcher.IsDispatchRequired) target.Dispatcher.Dispatch(Apply); else Apply();
    }

    internal sealed class NodeSession : IDisposable
    {
        readonly BindableObject _target;
        readonly IDotMotionNode _host;
        readonly object _gate = new();
        readonly LightTimeline _timeline = new();
        readonly SKPaint _fade = new();
        ContinuousLightRenderer? _renderer;
        INotifyCollectionChanged? _colors;
        State _state = new(new LightAppearance(), true, true, false, false, false, LightDefaults.Duration);
        long _lastTick;
        bool _active = true, _disposed;
        internal static int Created, Disposed;
        internal sealed record State(LightAppearance Appearance, bool Active, bool Animate, bool Reduced, bool Focused, bool Pressed, double Duration);
        internal NodeSession(BindableObject target, IDotMotionNodeFactory factory)
        {
            _target = target;
            _host = factory.Create(target, Draw);
            _host.Changed += HostChanged; _host.Destroyed += HostDestroyed;
            Interlocked.Increment(ref Created);
        }
        void HostChanged(object? s, EventArgs e) => Refresh();
        void HostDestroyed(object? s, EventArgs e) { Dispose(); _target.ClearValue(NodeSessionProperty); }
        void ColorsChanged(object? s, NotifyCollectionChangedEventArgs e)
        {
            if (_target.Dispatcher.IsDispatchRequired) _target.Dispatcher.Dispatch(Refresh); else Refresh();
        }
        internal void Refresh()
        {
            if (_disposed) return;
            var colors = GetColors(_target);
            if (!ReferenceEquals(colors, _colors))
            {
                if (_colors is not null) _colors.CollectionChanged -= ColorsChanged;
                _colors = colors; _colors.CollectionChanged += ColorsChanged;
            }
            var palette = colors.Count > 0 ? colors.Select(c => new SKColor((byte)(c.Red * 255), (byte)(c.Green * 255), (byte)(c.Blue * 255), (byte)(c.Alpha * 255))).ToArray()
                : PaletteCatalog.Find(GetPalette(_target)).Colors.Select(SKColor.Parse).ToArray();
            bool focused = GetFocusFeedbackEnabled(_target) && _host.IsFocused;
            bool pressed = GetPressFeedbackEnabled(_target) && _host.IsPressed;
            bool active = GetIsActive(_target);
            var style = new LightAppearance
            {
                Radius = GetCornerRadius(_target) >= 0 ? GetCornerRadius(_target) : _host.CornerRadius ?? 16,
                LineEnabled = GetLineEnabled(_target), LineWidth = GetLineWidth(_target), LineOpacity = GetLineOpacity(_target), LengthRatio = GetLengthRatio(_target),
                InnerGlowEnabled = GetInnerGlowEnabled(_target), InnerGlowSize = GetInnerGlowSize(_target),
                InnerGlowOpacity = pressed ? Math.Max(.8, GetInnerGlowOpacity(_target)) : GetInnerGlowOpacity(_target),
                OuterGlowEnabled = GetOuterGlowEnabled(_target), OuterGlowSize = GetOuterGlowSize(_target), OuterGlowOpacity = GetOuterGlowOpacity(_target),
                PulseAmount = GetPulseAmount(_target), PulseDuration = GetPulseDuration(_target), Padding = GetGlowPadding(_target), Colors = palette,
            };
            style = InputFocusAppearance.Resolve(style, focused, active, GetFocusLineWidth(_target));
            var next = new State(style, active || focused, GetIsAnimating(_target) && !focused && _host.IsForeground && _host.IsVisible,
                MotionPreferences.IsReduceMotionEnabled(), focused, pressed, GetDuration(_target));
            lock (_gate)
            {
                if (_disposed) return;
                if (_active != next.Active) { _active = next.Active; _timeline.SetActive(next.Active, next.Reduced); }
                if (!_host.IsForeground) { _timeline.FinishFade(); _lastTick = 0; }
                _state = next;
            }
            _host.RequestFrame();
        }
        bool Draw(SKCanvas canvas, double width, double height, double scale)
        {
            lock (_gate)
            {
                if (_disposed) return false;
                var state = _state;
                long now = Stopwatch.GetTimestamp();
                double elapsed = _lastTick == 0 ? 0 : Math.Clamp((now - _lastTick) / (double)Stopwatch.Frequency, 0, .1);
                _lastTick = now;
                _timeline.Advance(elapsed, state.Animate, state.Reduced, state.Duration, state.Appearance.PulseDuration);
                if (width <= 0 || height <= 0 || scale <= 0) return false;
                if (_timeline.Opacity <= .001 || !state.Appearance.HasVisibleLight) return _timeline.IsFading;
                _renderer ??= new ContinuousLightRenderer();
                int saved = canvas.Save();
                try
                {
                    float pad = (float)state.Appearance.Padding;
                    canvas.Scale((float)scale); canvas.Translate(-pad, -pad);
                    if (_timeline.Opacity < .999) { _fade.Color = SKColors.White.WithAlpha((byte)(255 * _timeline.Opacity)); canvas.SaveLayer(_fade); }
                    var size = new SKSize((float)(width / scale) + pad * 2, (float)(height / scale) + pad * 2);
                    var style = state.Appearance.ToStyle();
                    _renderer.DrawInnerGlow(canvas, size, style, (float)_timeline.RotationProgress, _timeline.Seconds);
                    _renderer.DrawForeground(canvas, size, style, (float)_timeline.RotationProgress, _timeline.Seconds);
                }
                finally { canvas.RestoreToCount(saved); }
                return _timeline.IsFading || (state.Animate && !state.Reduced && state.Active);
            }
        }
        internal SurfaceSnapshot Snapshot() => _host.Snapshot();
        internal State Effective { get { lock (_gate) return _state; } }
        internal double Phase { get { lock (_gate) return _timeline.RotationProgress; } }
        internal object Diagnostics() => new { Surface = Snapshot(), Effective, Phase };
        public void Dispose()
        {
            lock (_gate) { if (_disposed) return; _disposed = true; _renderer?.Dispose(); _renderer = null; _fade.Dispose(); }
            _host.Changed -= HostChanged; _host.Destroyed -= HostDestroyed;
            if (_colors is not null) _colors.CollectionChanged -= ColorsChanged;
            _host.Dispose(); Interlocked.Increment(ref Disposed);
        }
    }
}
