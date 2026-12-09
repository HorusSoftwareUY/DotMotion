using Windows.ApplicationModel.Core;
using System.Collections.ObjectModel;
using System.Collections.Specialized;
using System.Diagnostics;
using System.Runtime.CompilerServices;
using Microsoft.UI.Dispatching;
using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Controls;
using Microsoft.UI.Xaml.Controls.Primitives;
using Microsoft.UI.Xaml.Media;
using Microsoft.UI.Xaml.Input;
using Microsoft.UI.Xaml.Shapes;
using SkiaSharp;
using Uno.WinUI.Graphics2DSK;
using Windows.ApplicationModel;
using Windows.Foundation;
using Color = Windows.UI.Color;
using Application = Microsoft.UI.Xaml.Application;
using Button = Microsoft.UI.Xaml.Controls.Button;
using DatePicker = Microsoft.UI.Xaml.Controls.DatePicker;
using TimePicker = Microsoft.UI.Xaml.Controls.TimePicker;

namespace DotMotion.Effects;

/// <summary>Attaches an animated light to the boundary of an existing Uno control.</summary>
public static partial class BorderBeam
{
    static readonly ConditionalWeakTable<FrameworkElement, Attachment> Attachments = new();

    public static readonly DependencyProperty IsEnabledProperty = DependencyProperty.RegisterAttached(
        "IsEnabled", typeof(bool), typeof(BorderBeam), new PropertyMetadata(false, EnabledChanged));

    public static readonly DependencyProperty IsActiveProperty = DependencyProperty.RegisterAttached(
        "IsActive", typeof(bool), typeof(BorderBeam), new PropertyMetadata(true, MotionChanged));

    public static readonly DependencyProperty IsAnimatingProperty = DependencyProperty.RegisterAttached(
        "IsAnimating", typeof(bool), typeof(BorderBeam), new PropertyMetadata(true, MotionChanged));

    public static readonly DependencyProperty CornerRadiusProperty = DependencyProperty.RegisterAttached(
        "CornerRadius", typeof(double), typeof(BorderBeam), new PropertyMetadata(-1d, BoundsChanged));

    public static readonly DependencyProperty IsEditingProperty = DependencyProperty.RegisterAttached(
        "IsEditing", typeof(bool), typeof(BorderBeam), new PropertyMetadata(false, MotionChanged));

    /// <summary>Overrides the inferred uniform corner radius in logical units.</summary>
    public static double GetCornerRadius(DependencyObject target) => ReadNumber(target, CornerRadiusProperty, -1, 512, -1);
    public static void SetCornerRadius(DependencyObject target, double value) =>
        SetNumber(target, CornerRadiusProperty, double.IsNaN(value) ? -1 : value, -1, 512);

    /// <summary>Shows the focus outline while an app-managed editor or picker is open.</summary>
    public static bool GetIsEditing(DependencyObject target) => (bool)target.GetValue(IsEditingProperty);
    public static void SetIsEditing(DependencyObject target, bool value) => target.SetValue(IsEditingProperty, value);

    public static bool GetIsEnabled(DependencyObject target) => (bool)target.GetValue(IsEnabledProperty);
    public static void SetIsEnabled(DependencyObject target, bool value) => target.SetValue(IsEnabledProperty, value);
    public static bool GetIsActive(DependencyObject target) => (bool)target.GetValue(IsActiveProperty);
    public static void SetIsActive(DependencyObject target, bool value) => target.SetValue(IsActiveProperty, value);
    public static bool GetIsAnimating(DependencyObject target) => (bool)target.GetValue(IsAnimatingProperty);
    public static void SetIsAnimating(DependencyObject target, bool value) => target.SetValue(IsAnimatingProperty, value);

    static void EnabledChanged(DependencyObject sender, DependencyPropertyChangedEventArgs args)
    {
        if (sender is not FrameworkElement target || !Supports(target)) return;
        if (GetIsEnabled(target))
        {
            Attachments.GetValue(target, element => new Attachment(element)).Mount();
        }
        else if (Attachments.TryGetValue(target, out var attachment))
        {
            Attachments.Remove(target);
            attachment.Dispose();
        }
    }

    static bool Supports(FrameworkElement target) =>
        target is Border or Panel or Button or TextBox or ComboBox or AutoSuggestBox
            or DatePicker or CalendarDatePicker or TimePicker or Image or Rectangle
            or ScrollViewer or ListViewBase or FlipView or ItemsRepeater
        || target.GetType() == typeof(ContentControl);

    static void BoundsChanged(DependencyObject sender, DependencyPropertyChangedEventArgs args)
    {
        if (sender is FrameworkElement target && Attachments.TryGetValue(target, out var attachment))
            attachment.UpdateBounds();
    }

    static void MotionChanged(DependencyObject sender, DependencyPropertyChangedEventArgs args)
    {
        if (sender is FrameworkElement target && Attachments.TryGetValue(target, out var attachment))
            attachment.RefreshMotion();
    }

    sealed class Attachment : IDisposable
    {
        readonly FrameworkElement _target;
        Grid? _host;
        Canvas? _overlay;
        BeamCanvas? _beam;
        DispatcherQueueTimer? _timer;
        bool _lifecycleAttached;
        IDisposable? _motionObserver;
        bool _background, _active, _focused, _reducedMotion;
        long? _pressToken;
        long? _editingToken;
        DependencyProperty? _editingProperty;
        FlyoutBase? _flyout;
        bool _flyoutOpen;
        long _lastTick;
        ObservableCollection<Color>? _observedColors;
        BorderBeamPalette? _palette;
        SKColor[]? _colorSnapshot;

        internal Attachment(FrameworkElement target)
        {
            _target = target;
            target.Loaded += Loaded;
            target.Unloaded += Unloaded;
        }

        void Loaded(object sender, RoutedEventArgs args) => Mount();
        void Unloaded(object sender, RoutedEventArgs args) => Unmount();

        internal void Mount()
        {
            if (_host is not null || !_target.IsLoaded || FindHost() is not { } host
                || !SKCanvasElement.IsSupportedOnCurrentPlatform())
                return;

            _reducedMotion = MotionPreferences.IsReduceMotionEnabled();
            _focused = GetFocusFeedbackEnabled(_target) && IsFocusedOrEditing;
            _active = GetIsActive(_target) || _focused;
            var beam = new BeamCanvas { IsHitTestVisible = false };
            beam.Timeline.SetActive(_active, reducedMotion: true);
            var overlay = new Canvas { IsHitTestVisible = false, Children = { beam } };
            Grid.SetRowSpan(overlay, Math.Max(1, host.RowDefinitions.Count));
            Grid.SetColumnSpan(overlay, Math.Max(1, host.ColumnDefinitions.Count));

            _host = host;
            _overlay = overlay;
            _beam = beam;
            _timer = _target.DispatcherQueue.CreateTimer();
            _timer.Interval = TimeSpan.FromSeconds(1d / 60);
            _timer.Tick += Tick;
            CoreApplication.EnteredBackground += EnteredBackground;
            CoreApplication.LeavingBackground += LeavingBackground;
            _lifecycleAttached = true;
            _motionObserver = SystemMotionObserver.Start(RefreshMotionPreference, ResumeMotion);
            host.Children.Add(overlay);
            _target.LayoutUpdated += LayoutUpdated;
            if (_target is Button button)
                _pressToken = button.RegisterPropertyChangedCallback(ButtonBase.IsPressedProperty, InteractionChanged);
            if (_target is TextBox or AutoSuggestBox or DatePicker or TimePicker)
            {
                _target.GotFocus += FocusChanged;
                _target.LostFocus += FocusChanged;
            }
            _editingProperty = _target switch
            {
                ComboBox => ComboBox.IsDropDownOpenProperty,
                AutoSuggestBox => AutoSuggestBox.IsSuggestionListOpenProperty,
                CalendarDatePicker => CalendarDatePicker.IsCalendarOpenProperty,
                _ => null,
            };
            if (_editingProperty is { } property)
                _editingToken = _target.RegisterPropertyChangedCallback(property, InteractionChanged);
            if (_target is Button { Flyout: { } flyout })
            {
                _flyout = flyout;
                flyout.Opened += FlyoutOpened;
                flyout.Closed += FlyoutClosed;
            }
            RefreshAppearance();
        }

        Grid? FindHost()
        {
            for (var ancestor = VisualTreeHelper.GetParent(_target); ancestor is not null;
                 ancestor = VisualTreeHelper.GetParent(ancestor))
            {
                if (ancestor is Grid grid) return grid;
                if (ancestor is ScrollViewer or ListViewBase or FlipView) break;
            }
            return null;
        }

        void LayoutUpdated(object? sender, object args) => UpdateBounds();

        void FocusChanged(object sender, RoutedEventArgs args)
        {
            // The new focused element is available after the routed focus events complete.
            _target.DispatcherQueue.TryEnqueue(RefreshMotion);
        }

        void InteractionChanged(DependencyObject sender, DependencyProperty property) => RefreshMotion();

        void FlyoutOpened(object? sender, object args)
        {
            _flyoutOpen = true;
            RefreshMotion();
        }

        void FlyoutClosed(object? sender, object args)
        {
            _flyoutOpen = false;
            RefreshMotion();
        }

        bool IsFocusedOrEditing
        {
            get
            {
                if (GetIsEditing(_target) || _flyoutOpen
                    || _editingProperty is { } property && _target.GetValue(property) is true)
                    return true;

                if (_target is TextBox textBox)
                    return textBox.FocusState != FocusState.Unfocused;

                if (_target is not (AutoSuggestBox or DatePicker or TimePicker) || _target.XamlRoot is not { } root)
                    return false;

                for (var focused = FocusManager.GetFocusedElement(root) as DependencyObject; focused is not null;
                     focused = VisualTreeHelper.GetParent(focused))
                    if (ReferenceEquals(focused, _target)) return true;

                return false;
            }
        }

        bool ShouldAnimate => GetIsAnimating(_target) && !_focused;

        internal void UpdateBounds()
        {
            if (_beam is not { } beam || _overlay is not { } overlay)
                return;

            bool visible = _target.ActualWidth > 0 && _target.ActualHeight > 0;
            for (DependencyObject? element = _target; visible && element is UIElement view && !ReferenceEquals(view, _host);
                 element = VisualTreeHelper.GetParent(element))
                visible = view.Visibility == Visibility.Visible;
            var visibility = visible ? Visibility.Visible : Visibility.Collapsed;
            if (beam.Visibility != visibility)
            {
                beam.Visibility = visibility;
                UpdateTimer();
            }
            if (!visible) return;

            Point origin = _target.TransformToVisual(overlay).TransformPoint(new Point());
            double pad = GetGlowPadding(_target);
            double left = origin.X - pad, top = origin.Y - pad;
            double width = _target.ActualWidth + pad * 2, height = _target.ActualHeight + pad * 2;
            double radius = GetCornerRadius(_target);
            if (radius < 0)
            {
                var corners = _target switch
                {
                    Border border => border.CornerRadius,
                    Control control => control.CornerRadius,
                    Rectangle rectangle when rectangle.RadiusX == rectangle.RadiusY => new CornerRadius(rectangle.RadiusX),
                    _ => default,
                };
                radius = corners.TopLeft == corners.TopRight && corners.TopLeft == corners.BottomLeft
                    && corners.TopLeft == corners.BottomRight ? corners.TopLeft : 0;
            }
            radius = Math.Clamp(radius, 0, Math.Min(_target.ActualWidth, _target.ActualHeight) / 2);
            if (Canvas.GetLeft(beam) != left) Canvas.SetLeft(beam, left);
            if (Canvas.GetTop(beam) != top) Canvas.SetTop(beam, top);
            if (beam.Width != width) beam.Width = width;
            if (beam.Height != height) beam.Height = height;
            beam.SetRadius(radius);
        }

        internal void RefreshAppearance()
        {
            if (_beam is not { } beam) return;
            var colors = GetColors(_target);
            if (!ReferenceEquals(_observedColors, colors))
            {
                if (_observedColors is not null) _observedColors.CollectionChanged -= ColorsChanged;
                _observedColors = colors;
                if (_observedColors is not null) _observedColors.CollectionChanged += ColorsChanged;
                _colorSnapshot = null;
            }
            var palette = GetPalette(_target);
            if (_palette != palette)
            {
                _palette = palette;
                _colorSnapshot = null;
            }
            _colorSnapshot ??= colors is { Count: > 0 }
                ? colors.Select(color => new SKColor(color.R, color.G, color.B, color.A)).ToArray()
                : PaletteCatalog.Find(palette).Colors.Select(SKColor.Parse).ToArray();
            beam.SetAppearance(new LightAppearance
            {
                Colors = _colorSnapshot,
                LineEnabled = GetLineEnabled(_target),
                InnerGlowEnabled = GetInnerGlowEnabled(_target),
                OuterGlowEnabled = GetOuterGlowEnabled(_target),
                LineWidth = GetLineWidth(_target),
                LineOpacity = GetLineOpacity(_target),
                LengthRatio = GetLengthRatio(_target),
                InnerGlowSize = GetInnerGlowSize(_target),
                InnerGlowOpacity = GetInnerGlowOpacity(_target),
                OuterGlowSize = GetOuterGlowSize(_target),
                OuterGlowOpacity = GetOuterGlowOpacity(_target),
                PulseAmount = GetPulseAmount(_target),
                PulseDuration = GetPulseDuration(_target),
                Padding = GetGlowPadding(_target),
            }, GetFocusLineWidth(_target), GetDuration(_target));
            UpdateBounds();
            RefreshMotion();
        }

        void ColorsChanged(object? sender, NotifyCollectionChangedEventArgs args)
        {
            _colorSnapshot = null;
            RefreshAppearance();
        }

        internal void RefreshMotion()
        {
            if (_beam is not { } beam) return;
            bool active = GetIsActive(_target);
            _focused = GetFocusFeedbackEnabled(_target) && IsFocusedOrEditing;
            beam.SetFeedback(GetPressFeedbackEnabled(_target) && _target is Button { IsPressed: true }, _focused, active);

            bool visible = active || _focused;
            if (visible != _active)
            {
                _active = visible;
                beam.Timeline.SetActive(visible, _background || _reducedMotion);
            }
            beam.Invalidate();
            UpdateTimer();
        }

        void UpdateTimer()
        {
            if (_timer is not { } timer || _beam is not { } beam) return;
            if (!beam.HasVisibleLight) beam.Timeline.FinishFade();
            bool needsFrame = beam.HasVisibleLight && beam.Visibility == Visibility.Visible && !_background && !_reducedMotion
                && (beam.Timeline.IsFading || _active && ShouldAnimate);
            if (needsFrame && !timer.IsRunning)
            {
                _lastTick = Stopwatch.GetTimestamp();
                timer.Start();
            }
            else if (!needsFrame && timer.IsRunning)
            {
                timer.Stop();
            }
        }

        void Tick(DispatcherQueueTimer sender, object args)
        {
            if (_beam is not { } beam) return;
            long now = Stopwatch.GetTimestamp();
            double seconds = Math.Clamp(Stopwatch.GetElapsedTime(_lastTick, now).TotalSeconds, 0, .1);
            _lastTick = now;
            beam.Advance(seconds, ShouldAnimate);
            beam.Invalidate();
            UpdateTimer();
        }

        void EnteredBackground(object? sender, EnteredBackgroundEventArgs args)
        {
            _background = true;
            _beam?.Timeline.FinishFade();
            UpdateTimer();
        }

        void LeavingBackground(object? sender, LeavingBackgroundEventArgs args) => ResumeMotion();

        void ResumeMotion()
        {
            _background = false;
            RefreshMotionPreference();
        }

        void RefreshMotionPreference()
        {
            _reducedMotion = MotionPreferences.IsReduceMotionEnabled();
            if (_reducedMotion) _beam?.Timeline.FinishFade();
            RefreshMotion();
        }

        void Unmount()
        {
            if (_observedColors is not null) _observedColors.CollectionChanged -= ColorsChanged;
            _observedColors = null;
            _colorSnapshot = null;
            _target.LayoutUpdated -= LayoutUpdated;
            if (_target is Button button && _pressToken is { } token)
            {
                button.UnregisterPropertyChangedCallback(ButtonBase.IsPressedProperty, token);
                _pressToken = null;
            }
            _target.GotFocus -= FocusChanged;
            _target.LostFocus -= FocusChanged;
            if (_editingProperty is { } property && _editingToken is { } tokenEditing)
                _target.UnregisterPropertyChangedCallback(property, tokenEditing);
            _editingProperty = null;
            _editingToken = null;
            if (_flyout is { } flyout)
            {
                flyout.Opened -= FlyoutOpened;
                flyout.Closed -= FlyoutClosed;
                _flyout = null;
            }
            _flyoutOpen = false;
            if (_timer is { } timer)
            {
                timer.Stop();
                timer.Tick -= Tick;
            }
            if (_lifecycleAttached)
            {
                CoreApplication.EnteredBackground -= EnteredBackground;
                CoreApplication.LeavingBackground -= LeavingBackground;
                _lifecycleAttached = false;
            }
            _motionObserver?.Dispose();
            _motionObserver = null;
            if (_host is { } host && _overlay is { } overlay) host.Children.Remove(overlay);
            _beam?.Release();
            _timer = null;
            _beam = null;
            _overlay = null;
            _host = null;
            _background = false;
        }

        public void Dispose()
        {
            _target.Loaded -= Loaded;
            _target.Unloaded -= Unloaded;
            Unmount();
        }
    }

    sealed partial class BeamCanvas : SKCanvasElement
    {
        readonly SKPaint _fade = new();
        ContinuousLightRenderer? _renderer;
        LightAppearance _rest = new();
        LightAppearance _appearance;
        bool _released, _pressed, _focused, _active = true;
        double _focusLineWidth = 1.5, _duration = LightDefaults.Duration;

        internal BeamCanvas() => _appearance = _rest;

        internal LightTimeline Timeline { get; } = new();

        internal bool HasVisibleLight => _appearance.HasVisibleLight;

        internal void SetAppearance(LightAppearance appearance, double focusLineWidth, double duration)
        {
            _rest = appearance with { Radius = _rest.Radius };
            _focusLineWidth = focusLineWidth;
            _duration = duration;
            UpdateAppearance();
        }

        internal void Advance(double elapsed, bool animate) =>
            Timeline.Advance(elapsed, animate, false, _duration, _rest.PulseDuration);

        internal void SetRadius(double radius)
        {
            if (_rest.Radius == radius) return;
            _rest = _rest with { Radius = radius };
            UpdateAppearance();
            Invalidate();
        }

        internal void SetFeedback(bool pressed, bool focused, bool active)
        {
            if ((_pressed, _focused, _active) == (pressed, focused, active)) return;
            (_pressed, _focused, _active) = (pressed, focused, active);
            UpdateAppearance();
        }

        void UpdateAppearance()
        {
            var rest = _pressed ? _rest with { InnerGlowOpacity = Math.Max(.8, _rest.InnerGlowOpacity) } : _rest;
            _appearance = InputFocusAppearance.Resolve(rest, _focused, _active, _focusLineWidth);
        }

        protected override void RenderOverride(SKCanvas canvas, Size area)
        {
            if (_released || !HasVisibleLight || Timeline.Opacity <= .001 || area.Width <= _appearance.Padding * 2 || area.Height <= _appearance.Padding * 2)
                return;

            _renderer ??= new ContinuousLightRenderer();
            var size = new SKSize((float)area.Width, (float)area.Height);
            var style = _appearance.ToStyle();
            int saved = canvas.Save();
            try
            {
                if (Timeline.Opacity < .999)
                {
                    _fade.Color = SKColors.White.WithAlpha((byte)(255 * Timeline.Opacity));
                    canvas.SaveLayer(_fade);
                }
                double pulseSeconds = Timeline.PulseProgress * _rest.PulseDuration;
                _renderer.DrawInnerGlow(canvas, size, style, (float)Timeline.RotationProgress, pulseSeconds);
                _renderer.DrawForeground(canvas, size, style, (float)Timeline.RotationProgress, pulseSeconds);
            }
            finally { canvas.RestoreToCount(saved); }
        }

        internal void Release()
        {
            _released = true;
            _renderer?.Dispose();
            _fade.Dispose();
        }
    }
}
