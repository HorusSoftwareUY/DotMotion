using System.ComponentModel;
using System.Collections;
using Microsoft.Maui.Controls.Shapes;
using Microsoft.Maui.Layouts;
using Microsoft.Maui.Platform;
using Beam = DotMotion.BorderBeam;

namespace DotMotion.Effects;

/// <summary>Adds decorative light to an existing MAUI View without changing its managed parent.</summary>
public static partial class BorderBeam
{
    static bool Finite(object value, double min, double max) => value is double d && double.IsFinite(d) && d >= min && d <= max;
    static BindableProperty Option<T>(string name, T initial, Func<object, bool>? validate = null) => BindableProperty.CreateAttached(
        name, typeof(T), typeof(BorderBeam), initial,
        validateValue: (_, value) => validate?.Invoke(value) ?? true, propertyChanged: Changed);
    /// <summary>Enables automatic decoration on this existing View.</summary>
    public static readonly BindableProperty IsEnabledProperty = Option("IsEnabled", false);
    /// <summary>Fades the light in or out.</summary>
    public static readonly BindableProperty IsActiveProperty = Option("IsActive", true);
    /// <summary>Runs or pauses the light animation.</summary>
    public static readonly BindableProperty IsAnimatingProperty = Option("IsAnimating", true);
    /// <summary>Predefined gradient palette; custom Colors take precedence.</summary>
    public static readonly BindableProperty PaletteProperty = Option("Palette", DotMotion.BorderBeamPalette.Spectrum, value => Enum.IsDefined((DotMotion.BorderBeamPalette)value));
    /// <summary>Shows the crisp outline.</summary>
    public static readonly BindableProperty LineEnabledProperty = Option("LineEnabled", true);
    /// <summary>Shows the inner glow.</summary>
    public static readonly BindableProperty InnerGlowEnabledProperty = Option("InnerGlowEnabled", true);
    /// <summary>Shows the outer halo within available clipping space.</summary>
    public static readonly BindableProperty OuterGlowEnabledProperty = Option("OuterGlowEnabled", true);
    /// <summary>Outline width in dp, from 0 to 24.</summary>
    public static readonly BindableProperty LineWidthProperty = Option("LineWidth", LightDefaults.LineWidth, value => Finite(value, 0, 24));
    /// <summary>Illuminated outline fraction from 0 to 1.</summary>
    public static readonly BindableProperty LengthRatioProperty = Option("LengthRatio", LightDefaults.LengthRatio, value => Finite(value, 0, 1));
    /// <summary>Resting line opacity from 0 to 1. Focus feedback uses full line opacity.</summary>
    public static readonly BindableProperty LineOpacityProperty = Option("LineOpacity", LightDefaults.LineOpacity, value => Finite(value, 0, 1));
    /// <summary>Uniform radius in dp; -1 infers a full uniform clip or a native Border/Button/ImageButton/BoxView radius.</summary>
    public static readonly BindableProperty CornerRadiusProperty = Option("CornerRadius", -1d, value => Finite(value, -1, 512));
    /// <summary>Explicit, reversible removal of the native input frame/background; native editing remains unchanged.</summary>
    public static readonly BindableProperty RemoveNativeBorderProperty = Option("RemoveNativeBorder", false);
    /// <summary>Opt-in uniform minimum horizontal text inset in dp. -1 preserves native padding (borderless Entry keeps its 12 dp inset).</summary>
    public static readonly BindableProperty InputHorizontalPaddingProperty = Option("InputHorizontalPadding", -1d,
        value => value is double d && double.IsFinite(d) && (d == -1 || d >= 0 && d <= 256));
    /// <summary>Seconds per circuit.</summary>
    public static readonly BindableProperty DurationProperty = Option("Duration", LightDefaults.Duration, value => Finite(value, .1, 120));
    /// <summary>Inner glow depth in dp.</summary>
    public static readonly BindableProperty InnerGlowSizeProperty = Option("InnerGlowSize", LightDefaults.InnerGlowSize, value => Finite(value, 0, 512));
    /// <summary>Inner glow opacity from 0 to 1.</summary>
    public static readonly BindableProperty InnerGlowOpacityProperty = Option("InnerGlowOpacity", LightDefaults.InnerGlowOpacity, value => Finite(value, 0, 1));
    /// <summary>Outer halo size in dp.</summary>
    public static readonly BindableProperty OuterGlowSizeProperty = Option("OuterGlowSize", LightDefaults.OuterGlowSize, value => Finite(value, 0, 128));
    /// <summary>Outer halo opacity from 0 to 1.</summary>
    public static readonly BindableProperty OuterGlowOpacityProperty = Option("OuterGlowOpacity", LightDefaults.OuterGlowOpacity, value => Finite(value, 0, 1));
    /// <summary>Breathing amplitude; 0 disables breathing.</summary>
    public static readonly BindableProperty PulseAmountProperty = Option("PulseAmount", LightDefaults.PulseAmount, value => Finite(value, 0, 1));
    /// <summary>Seconds per breath.</summary>
    public static readonly BindableProperty PulseDurationProperty = Option("PulseDuration", LightDefaults.PulseDuration, value => Finite(value, .1, 120));
    /// <summary>Decoration space in dp; does not change consumer padding.</summary>
    public static readonly BindableProperty GlowPaddingProperty = Option("GlowPadding", LightDefaults.GlowPadding, value => Finite(value, 0, 256));
    /// <summary>Emphasizes supported inputs while editing or their selector is open; not persistent selection.</summary>
    public static readonly BindableProperty FocusFeedbackEnabledProperty = Option("FocusFeedbackEnabled", true);
    /// <summary>Minimum outline width in dp while an input is editing or its selector is open.</summary>
    public static readonly BindableProperty FocusLineWidthProperty = Option("FocusLineWidth", 1.5d, value => Finite(value, 0, 24));
    /// <summary>Brightens the glow during a native Button press; commands remain native.</summary>
    public static readonly BindableProperty PressFeedbackEnabledProperty = Option("PressFeedbackEnabled", true);
    /// <summary>Per-view custom MAUI colors; empty uses Palette. Modify this UI collection on the UI thread.</summary>
    public static readonly BindableProperty ColorsProperty = BindableProperty.CreateAttached("Colors",
        typeof(System.Collections.ObjectModel.ObservableCollection<Color>), typeof(BorderBeam), null,
        defaultValueCreator: _ => new System.Collections.ObjectModel.ObservableCollection<Color>(), propertyChanged: Changed);
    static readonly BindableProperty LayersProperty = BindableProperty.CreateAttached("Layers", typeof(HashSet<Session>), typeof(BorderBeam), null);
    internal static int NativeLayerCount(View host) => (host.GetValue(LayersProperty) as HashSet<Session>)?.Count(s => s.NativeMounted) ?? 0;
    static readonly BindableProperty PendingProperty = BindableProperty.CreateAttached("Pending", typeof(bool), typeof(BorderBeam), false);
    static readonly BindableProperty SessionProperty = BindableProperty.CreateAttached("Session", typeof(Session), typeof(BorderBeam), null);

    /// <summary>Enables automatic decoration on this existing View.</summary>
    public static bool GetIsEnabled(BindableObject view) => (bool)view.GetValue(IsEnabledProperty);
    /// <summary>Enables automatic decoration on this existing View.</summary>
    public static void SetIsEnabled(BindableObject view, bool value) => view.SetValue(IsEnabledProperty, value);
    /// <summary>Fades the light in or out.</summary>
    public static bool GetIsActive(BindableObject view) => (bool)view.GetValue(IsActiveProperty);
    /// <summary>Fades the light in or out.</summary>
    public static void SetIsActive(BindableObject view, bool value) => view.SetValue(IsActiveProperty, value);
    /// <summary>Runs or pauses the light animation.</summary>
    public static bool GetIsAnimating(BindableObject view) => (bool)view.GetValue(IsAnimatingProperty);
    /// <summary>Runs or pauses the light animation.</summary>
    public static void SetIsAnimating(BindableObject view, bool value) => view.SetValue(IsAnimatingProperty, value);
    /// <summary>Predefined gradient palette; custom Colors take precedence.</summary>
    public static DotMotion.BorderBeamPalette GetPalette(BindableObject view) => (DotMotion.BorderBeamPalette)view.GetValue(PaletteProperty);
    /// <summary>Predefined gradient palette; custom Colors take precedence.</summary>
    public static void SetPalette(BindableObject view, DotMotion.BorderBeamPalette value) => view.SetValue(PaletteProperty, value);
    /// <summary>Shows the crisp outline.</summary>
    public static bool GetLineEnabled(BindableObject view) => (bool)view.GetValue(LineEnabledProperty);
    /// <summary>Shows the crisp outline.</summary>
    public static void SetLineEnabled(BindableObject view, bool value) => view.SetValue(LineEnabledProperty, value);
    /// <summary>Shows the inner glow.</summary>
    public static bool GetInnerGlowEnabled(BindableObject view) => (bool)view.GetValue(InnerGlowEnabledProperty);
    /// <summary>Shows the inner glow.</summary>
    public static void SetInnerGlowEnabled(BindableObject view, bool value) => view.SetValue(InnerGlowEnabledProperty, value);
    /// <summary>Shows the outer halo within available clipping space.</summary>
    public static bool GetOuterGlowEnabled(BindableObject view) => (bool)view.GetValue(OuterGlowEnabledProperty);
    /// <summary>Shows the outer halo within available clipping space.</summary>
    public static void SetOuterGlowEnabled(BindableObject view, bool value) => view.SetValue(OuterGlowEnabledProperty, value);
    /// <summary>Outline width in dp, from 0 to 24.</summary>
    public static double GetLineWidth(BindableObject view) => (double)view.GetValue(LineWidthProperty);
    /// <summary>Outline width in dp, from 0 to 24.</summary>
    public static void SetLineWidth(BindableObject view, double value) => view.SetValue(LineWidthProperty, value);
    /// <summary>Resting line opacity from 0 to 1.</summary>
    public static double GetLineOpacity(BindableObject view) => (double)view.GetValue(LineOpacityProperty);
    public static void SetLineOpacity(BindableObject view, double value) => view.SetValue(LineOpacityProperty, value);

    /// <summary>Illuminated outline fraction from 0 to 1.</summary>
    public static double GetLengthRatio(BindableObject view) => (double)view.GetValue(LengthRatioProperty);
    /// <summary>Illuminated outline fraction from 0 to 1.</summary>
    public static void SetLengthRatio(BindableObject view, double value) => view.SetValue(LengthRatioProperty, value);
    /// <summary>Uniform radius in dp; -1 infers a full uniform clip or a native Border/Button/ImageButton/BoxView radius.</summary>
    public static double GetCornerRadius(BindableObject view) => (double)view.GetValue(CornerRadiusProperty);
    /// <summary>Uniform radius in dp; -1 infers a full uniform clip or a native Border/Button/ImageButton/BoxView radius.</summary>
    public static void SetCornerRadius(BindableObject view, double value) => view.SetValue(CornerRadiusProperty, value);
    /// <summary>Explicit, reversible removal of the native input frame/background; native editing remains unchanged.</summary>
    public static bool GetRemoveNativeBorder(BindableObject view) => (bool)view.GetValue(RemoveNativeBorderProperty);
    /// <summary>Explicit, reversible removal of the native input frame/background; native editing remains unchanged.</summary>
    public static void SetRemoveNativeBorder(BindableObject view, bool value) => view.SetValue(RemoveNativeBorderProperty, value);
    /// <summary>Gets the opt-in minimum horizontal input inset; -1 preserves the native value.</summary>
    public static double GetInputHorizontalPadding(BindableObject view) => (double)view.GetValue(InputHorizontalPaddingProperty);
    /// <summary>Sets a uniform minimum horizontal input inset in dp; does not change layout margins or padding.</summary>
    public static void SetInputHorizontalPadding(BindableObject view, double value) => view.SetValue(InputHorizontalPaddingProperty, value);
    /// <summary>Seconds per circuit.</summary>
    public static double GetDuration(BindableObject view) => (double)view.GetValue(DurationProperty);
    /// <summary>Seconds per circuit.</summary>
    public static void SetDuration(BindableObject view, double value) => view.SetValue(DurationProperty, value);
    /// <summary>Inner glow depth in dp.</summary>
    public static double GetInnerGlowSize(BindableObject view) => (double)view.GetValue(InnerGlowSizeProperty);
    /// <summary>Inner glow depth in dp.</summary>
    public static void SetInnerGlowSize(BindableObject view, double value) => view.SetValue(InnerGlowSizeProperty, value);
    /// <summary>Inner glow opacity from 0 to 1.</summary>
    public static double GetInnerGlowOpacity(BindableObject view) => (double)view.GetValue(InnerGlowOpacityProperty);
    /// <summary>Inner glow opacity from 0 to 1.</summary>
    public static void SetInnerGlowOpacity(BindableObject view, double value) => view.SetValue(InnerGlowOpacityProperty, value);
    /// <summary>Outer halo size in dp.</summary>
    public static double GetOuterGlowSize(BindableObject view) => (double)view.GetValue(OuterGlowSizeProperty);
    /// <summary>Outer halo size in dp.</summary>
    public static void SetOuterGlowSize(BindableObject view, double value) => view.SetValue(OuterGlowSizeProperty, value);
    /// <summary>Outer halo opacity from 0 to 1.</summary>
    public static double GetOuterGlowOpacity(BindableObject view) => (double)view.GetValue(OuterGlowOpacityProperty);
    /// <summary>Outer halo opacity from 0 to 1.</summary>
    public static void SetOuterGlowOpacity(BindableObject view, double value) => view.SetValue(OuterGlowOpacityProperty, value);
    /// <summary>Breathing amplitude; 0 disables breathing.</summary>
    public static double GetPulseAmount(BindableObject view) => (double)view.GetValue(PulseAmountProperty);
    /// <summary>Breathing amplitude; 0 disables breathing.</summary>
    public static void SetPulseAmount(BindableObject view, double value) => view.SetValue(PulseAmountProperty, value);
    /// <summary>Seconds per breath.</summary>
    public static double GetPulseDuration(BindableObject view) => (double)view.GetValue(PulseDurationProperty);
    /// <summary>Seconds per breath.</summary>
    public static void SetPulseDuration(BindableObject view, double value) => view.SetValue(PulseDurationProperty, value);
    /// <summary>Decoration space in dp; does not change consumer padding.</summary>
    public static double GetGlowPadding(BindableObject view) => (double)view.GetValue(GlowPaddingProperty);
    /// <summary>Decoration space in dp; does not change consumer padding.</summary>
    public static void SetGlowPadding(BindableObject view, double value) => view.SetValue(GlowPaddingProperty, value);
    /// <summary>Emphasizes supported inputs while editing or their selector is open; not persistent selection.</summary>
    public static bool GetFocusFeedbackEnabled(BindableObject view) => (bool)view.GetValue(FocusFeedbackEnabledProperty);
    /// <summary>Emphasizes supported inputs while editing or their selector is open; not persistent selection.</summary>
    public static void SetFocusFeedbackEnabled(BindableObject view, bool value) => view.SetValue(FocusFeedbackEnabledProperty, value);
    /// <summary>Minimum outline width in dp while an input is editing or its selector is open.</summary>
    public static double GetFocusLineWidth(BindableObject view) => (double)view.GetValue(FocusLineWidthProperty);
    /// <summary>Minimum outline width in dp while an input is editing or its selector is open.</summary>
    public static void SetFocusLineWidth(BindableObject view, double value) => view.SetValue(FocusLineWidthProperty, value);
    /// <summary>Brightens the glow during a native Button press; commands remain native.</summary>
    public static bool GetPressFeedbackEnabled(BindableObject view) => (bool)view.GetValue(PressFeedbackEnabledProperty);
    /// <summary>Brightens the glow during a native Button press; commands remain native.</summary>
    public static void SetPressFeedbackEnabled(BindableObject view, bool value) => view.SetValue(PressFeedbackEnabledProperty, value);
    /// <summary>Gets the per-view gradient colors.</summary>
    public static System.Collections.ObjectModel.ObservableCollection<Color> GetColors(BindableObject view) => (System.Collections.ObjectModel.ObservableCollection<Color>)view.GetValue(ColorsProperty);
    /// <summary>Sets the custom gradient collection.</summary>
    public static void SetColors(BindableObject view, System.Collections.ObjectModel.ObservableCollection<Color> value) => view.SetValue(ColorsProperty, value);

    internal static DotMotion.Rendering.SurfaceSnapshot? Snapshot(View view) => (view.GetValue(SessionProperty) as Session)?.Snapshot();
    internal static object? NativeDiagnostics(View view) => (view.GetValue(SessionProperty) as Session)?.NativeDiagnostics();
    internal static View? Host(View view) => (view.GetValue(SessionProperty) as Session)?.Host;
    internal static bool IsMounted(View view) => Host(view) is not null;
    internal static Rect? DecorationBounds(View view) => (view.GetValue(SessionProperty) as Session)?.TargetBounds();
    internal static Rect? Viewport(View view) => (view.GetValue(SessionProperty) as Session)?.Viewport();
    internal static bool IsDrawingVisible(View view) => (view.GetValue(SessionProperty) as Session)?.DrawingVisible == true;
    internal static bool HasAlignedDecoration(View view) => view.GetValue(SessionProperty) is Session session && session.IsAligned();
    // Private diagnostics report effective rendering, not copies of the consumer's bound values.
    internal sealed record FeedbackSnapshot(bool Editing, bool Active, bool Animating, bool LineEnabled,
        double LineWidth, double LengthRatio, double CornerRadius, bool InnerGlowEnabled, bool OuterGlowEnabled);
    internal static FeedbackSnapshot? EffectiveAppearance(View view) => (view.GetValue(SessionProperty) as Session)?.EffectiveAppearance();
    static void Changed(BindableObject bindable, object oldValue, object newValue)
    {
        if (bindable is not View view) { ChangeNode(bindable); return; }
        if ((bool)view.GetValue(PendingProperty)) return;
        view.SetValue(PendingProperty, true);
        // A recycled cell propagates BindingContext while enumerating its children.
        // Reconcile only after that traversal; never add/remove a sibling from that callback.
        view.Dispatcher.Dispatch(() =>
        {
            view.SetValue(PendingProperty, false);
            Apply(view);
        });
    }
    static void Apply(View view)
    {
        var session = (Session?)view.GetValue(SessionProperty);
        if (!GetIsEnabled(view))
        {
            session?.Dispose(); view.ClearValue(SessionProperty); return;
        }
        if (session is null) { session = new Session(view); view.SetValue(SessionProperty, session); }
        session.Update();
    }

    sealed class Session : IDisposable
    {
        readonly View _target;
        Beam _beam = new() { InputTransparent = true, GlowPadding = 24 };
        DecorationLayer _layer;
        readonly NativeInputAppearance _frame;
        BindableObject? _clip, _shape;
        bool _focused;
        View? _parent;
        readonly List<View> _ancestors = [];
        public View? Host => _parent;
        public bool NativeMounted => _layer.Handler?.PlatformView is
#if IOS
            UIKit.UIView { Superview: not null };
#elif ANDROID
            Android.Views.View { Parent: not null };
#else
            object;
#endif
        public bool DrawingVisible => _beam.IsVisible && _parent is not null;
        bool _pressed, _loaded, _disposed, _mountPending, _layoutPending, _arranging;
        int _measureSignals, _layoutPasses;
        public Session(View target)
        {
            _target = target; _frame = new NativeInputAppearance(target);
            _layer = new DecorationLayer(this, _beam) { InputTransparent = true, CascadeInputTransparent = true };
            target.Loaded += Loaded; target.Unloaded += Unloaded; target.ParentChanged += ParentChanged;
            target.PropertyChanged += TargetChanged; target.HandlerChanged += HandlerChanged;
            target.BindingContextChanged += ContextChanged;
            if (InputFeedback.Supports(target)) { target.Focused += FocusChanged; target.Unfocused += FocusChanged; }
            ObserveRadius();
            if (target is Button button) { button.Pressed += Pressed; button.Released += Released; }
            if (target.IsLoaded) { _loaded = true; ReconcileLater(); }
        }
        void Loaded(object? s, EventArgs e) { _loaded = true; ReconcileLater(); }
        void Unloaded(object? s, EventArgs e) { _loaded = false; _pressed = false; if (InputFeedback.Supports(_target)) InputFeedback.Close(_target); ReconcileLater(); }
        void ParentChanged(object? s, EventArgs e) => ReconcileLater();
        void ReconcileLater()
        {
            if (_disposed || _mountPending) return;
            _mountPending = true;
            _target.Dispatcher.Dispatch(() =>
            {
                _mountPending = false;
                if (_disposed) return;
                Unmount();
                _loaded = _target.IsLoaded;
                if (_loaded) Mount();
                Update();
            });
        }
        void ContextChanged(object? s, EventArgs e)
        {
            // A recycled view must not carry press/focus feedback into the next data item.
            _pressed = false;
            if (InputFeedback.Supports(_target)) InputFeedback.Close(_target);
            ReconcileLater(); Update();
        }
        void HandlerChanged(object? s, EventArgs e) { _frame.Restore(); ReconcileLater(); }
        void FocusChanged(object? s, FocusEventArgs e) => Update();
        void Pressed(object? s, EventArgs e) { _pressed = true; Update(); }
        void Released(object? s, EventArgs e) { _pressed = false; Update(); }
        void ObserveRadius()
        {
            if (_clip is not null) _clip.PropertyChanged -= RadiusChanged;
            if (_shape is not null) _shape.PropertyChanged -= RadiusChanged;
            _clip = _target.Clip;
            _shape = (_target as Border)?.StrokeShape as BindableObject;
            if (_clip is not null) _clip.PropertyChanged += RadiusChanged;
            if (_shape is not null) _shape.PropertyChanged += RadiusChanged;
        }
        void RadiusChanged(object? s, PropertyChangedEventArgs e) => Update();
        void TargetChanged(object? s, PropertyChangedEventArgs e)
        {
            if (e.PropertyName is "Clip" or "StrokeShape") { ObserveRadius(); Update(); }
            else if (e.PropertyName is "Bounds" or "X" or "Y" or "Width" or "Height" or "Margin"
                or "IsVisible" or "IsEnabled" or "CornerRadius" or "ZIndex" or "IsFocused" or "IsOpen"
                or "TranslationX" or "TranslationY" or "Scale" or "ScaleX" or "ScaleY" or "Rotation" or "Opacity") Update();
        }
        void Mount()
        {
            if (_parent is not null || _target.Parent is null) return;
            // Choose the existing nearest layout, never insert into its managed Children.
            var host = _target.Parent as View;
            while (host is not null && host is not Layout && host is not Microsoft.Maui.Controls.ContentView && host is not Border)
                host = host.Parent as View;
            if (host?.Handler?.MauiContext is null) return;
            var ownerCollection = FindCollection();
            if (ownerCollection is not null && !ContainsItem(ownerCollection, _target.BindingContext)) return;
            _parent = host;
            // Watch the whole visual ancestry for scrolling/visibility. Do not insert children into stacks.
            for (Element? ancestor = _target.Parent; ancestor is not null; ancestor = ancestor.Parent)
            {
                if (ancestor is not View view) continue;
                _ancestors.Add(view); view.PropertyChanged += AncestorChanged; view.ParentChanged += AncestorParentChanged;
                if (view is ScrollView scroll) scroll.Scrolled += Scrolled;
                if (view is CollectionView collection) collection.Scrolled += CollectionScrolled;
            }
            // Parent supplies Page/Window/BindingContext to the drawing control, while the
            // native-only sibling stays outside the layout's measurement and spacing.
            // A native overlay is not reinserted by MAUI's Children handler. Recreate its
            // view tree on remount so Loaded/Unloaded and GPU resources have one owner.
            _beam = new Beam { InputTransparent = true, GlowPadding = 24 };
            _layer = new DecorationLayer(this, _beam) { InputTransparent = true, CascadeInputTransparent = true };
            _layer.MeasureInvalidated += DecorationMeasureInvalidated;
            _beam.MeasureInvalidated += DecorationMeasureInvalidated;
            _layer.Parent = host;
            var platform = _layer.ToPlatform(host.Handler.MauiContext);
#if IOS
            if (host.Handler.PlatformView is UIKit.UIView container)
            {
                platform.UserInteractionEnabled = false;
                platform.AccessibilityElementsHidden = true;
                container.AddSubview(platform);
            }
#elif ANDROID
            if (host.Handler.PlatformView is Android.Views.ViewGroup container)
            {
                platform.Clickable = false; platform.Focusable = false;
                platform.ImportantForAccessibility = Android.Views.ImportantForAccessibility.NoHideDescendants;
                ((Android.Views.ViewGroupOverlay)container.Overlay!).Add(platform);
            }
#endif
            if (host.GetValue(LayersProperty) is not HashSet<Session> layers)
            { layers = []; host.SetValue(LayersProperty, layers); }
            layers.Add(this);
            Update();
        }
        void DecorationMeasureInvalidated(object? sender, EventArgs e)
        {
            if (_disposed || _parent is null) return;
            _measureSignals++;
            if (_layoutPending) return;
            _layoutPending = true;
            var layer = _layer;
            _target.Dispatcher.Dispatch(() =>
            {
                _layoutPending = false;
                if (!_disposed && _parent is not null && ReferenceEquals(layer, _layer)) ArrangeDecoration();
            });
        }
        void AncestorParentChanged(object? s, EventArgs e) => ReconcileLater();
        CollectionView? FindCollection()
        {
            for (Element? n = _target.Parent; n is not null; n = n.Parent)
                if (n is CollectionView collection) return collection;
            return null;
        }
        static bool ContainsItem(CollectionView collection, object? context)
        {
            if (context is null || collection.ItemsSource is not IEnumerable source) return false;
            foreach (var item in source)
            {
                if (Equals(item, context)) return true;
                if (collection.IsGrouped && item is IEnumerable group)
                    foreach (var child in group) if (Equals(child, context)) return true;
            }
            return false;
        }
        void AncestorChanged(object? s, PropertyChangedEventArgs e)
        {
            if (s is CollectionView && e.PropertyName == nameof(ItemsView.ItemsSource)) { ReconcileLater(); return; }
            if (e.PropertyName is "Bounds" or "X" or "Y" or "Width" or "Height" or "Padding" or "Margin"
                or "TranslationX" or "TranslationY" or "IsVisible" or "IsEnabled") Update();
        }
        void Scrolled(object? s, ScrolledEventArgs e) => Update();
        void CollectionScrolled(object? s, ItemsViewScrolledEventArgs e) => Update();
        void Unmount()
        {
#if ANDROID
            // This native-only layer is ours, not a child owned by MAUI's layout
            // handler. Removing it from ViewGroupOverlay does not dispose its Java
            // peer, which retains the managed layout delegate/session/target.
            var ownedNativeLayer = _layer.Handler?.PlatformView as Android.Views.View;
#endif
            _layer.MeasureInvalidated -= DecorationMeasureInvalidated;
            _beam.MeasureInvalidated -= DecorationMeasureInvalidated;
            _beam.IsVisible = false; _frame.Restore();
            foreach (var view in _ancestors)
            {
                view.PropertyChanged -= AncestorChanged; view.ParentChanged -= AncestorParentChanged;
                if (view is ScrollView scroll) scroll.Scrolled -= Scrolled;
                if (view is CollectionView collection) collection.Scrolled -= CollectionScrolled;
            }
            _ancestors.Clear();
#if IOS
            if (_layer.Handler?.PlatformView is UIKit.UIView native) native.RemoveFromSuperview();
#elif ANDROID
            if (_parent?.Handler?.PlatformView is Android.Views.ViewGroup container && _layer.Handler?.PlatformView is Android.Views.View native)
                ((Android.Views.ViewGroupOverlay)container.Overlay!).Remove(native);
#endif
            (_parent?.GetValue(LayersProperty) as HashSet<Session>)?.Remove(this);
            // Native-only removal is not a managed Children removal. Explicitly release
            // the decoration's timer/surface; a remount always creates a fresh tree.
            _beam.ReleaseAttachedDecoration();
            _layer.Children.Clear();
            _layer.Handler?.DisconnectHandler();
            _layer.Parent = null; _parent = null;
#if ANDROID
            ownedNativeLayer?.Dispose();
#endif
        }
        static Point Origin(View view)
        {
            double x = 0, y = 0;
            for (Element? node = view; node is not null; node = node.Parent)
            {
                if (node is View v) { x += v.X + v.TranslationX; y += v.Y + v.TranslationY; }
                if (node != view && node is ScrollView scroll) { x -= scroll.ScrollX; y -= scroll.ScrollY; }
            }
            return new Point(x, y);
        }
        Rect BoundsInHost(View view)
        {
            var origin = Origin(view); var host = _parent is null ? Point.Zero : Origin(_parent);
            return new Rect(origin.X - host.X - view.TranslationX, origin.Y - host.Y - view.TranslationY, view.Width, view.Height);
        }
        public Rect TargetBounds() => BoundsInHost(_target);
        public Rect Viewport()
        {
            double halo = _beam.GlowPadding;
            Rect clip = new(-halo, -halo, Math.Max(0, _parent?.Width ?? 0) + 2*halo, Math.Max(0, _parent?.Height ?? 0) + 2*halo);
            foreach (var view in _ancestors)
                if (view is ScrollView) clip = clip.Intersect(BoundsInHost(view));
            return clip;
        }
        bool VisibleInCollection()
        {
            var collection = _ancestors.OfType<CollectionView>().FirstOrDefault();
            if (collection is null) return true;
#if IOS
            if (_target.Handler?.PlatformView is UIKit.UIView v && collection.Handler?.PlatformView is UIKit.UIView list)
                return v.Window is not null && v.ConvertRectToView(v.Bounds, list).IntersectsWith(list.Bounds);
#elif ANDROID
            if (_target.Handler?.PlatformView is Android.Views.View v && collection.Handler?.PlatformView is Android.Views.View list)
            {
                using var rect = new Android.Graphics.Rect(); using var listRect = new Android.Graphics.Rect();
                return v.GetGlobalVisibleRect(rect) && list.GetGlobalVisibleRect(listRect) && Android.Graphics.Rect.Intersects(rect, listRect);
            }
#endif
            return false;
        }
        public void Update()
        {
            bool focused = _focused = GetFocusFeedbackEnabled(_target) && InputFeedback.IsEditing(_target);
            bool visible = _loaded && _parent is not null && _target.IsVisible && _ancestors.All(v => v.IsVisible)
                && TargetBounds().IntersectsWith(Viewport()) && VisibleInCollection();
            if (!_target.IsEnabled || !visible) _pressed = false;
            _beam.IsVisible = visible;
            _beam.IsActive = (GetIsActive(_target) || focused) && _loaded;
            _beam.IsAnimating = GetIsAnimating(_target) && !focused && visible;
            _beam.Palette = GetPalette(_target);
            _beam.Colors = GetColors(_target);
            _beam.Duration = GetDuration(_target);
            _beam.InnerGlowSize = GetInnerGlowSize(_target);
            _beam.OuterGlowSize = GetOuterGlowSize(_target);
            _beam.OuterGlowOpacity = GetOuterGlowOpacity(_target);
            _beam.PulseAmount = GetPulseAmount(_target);
            _beam.PulseDuration = GetPulseDuration(_target);
            _beam.GlowPadding = GetGlowPadding(_target);
            _beam.LineEnabled = focused || GetLineEnabled(_target);
            _beam.LineOpacity = focused ? 1 : GetLineOpacity(_target);
            _beam.LineWidth = focused ? Math.Max(GetFocusLineWidth(_target), GetLineWidth(_target)) : GetLineWidth(_target);
            _beam.LengthRatio = focused ? 1 : GetLengthRatio(_target);
            _beam.InnerGlowEnabled = GetInnerGlowEnabled(_target) && (!focused || GetIsActive(_target));
            _beam.OuterGlowEnabled = GetOuterGlowEnabled(_target) && (!focused || GetIsActive(_target));
            _beam.CornerRadius = GetCornerRadius(_target) >= 0 ? GetCornerRadius(_target) : UniformCornerRadius.Resolve(_target, 16);
            // Only light feedback: commands, native styles and persistent selection remain app-owned.
            _beam.InnerGlowOpacity = _pressed && GetPressFeedbackEnabled(_target) ? Math.Max(.8, GetInnerGlowOpacity(_target)) : GetInnerGlowOpacity(_target);
            _layer.ZIndex = _target.ZIndex == int.MaxValue ? int.MaxValue : _target.ZIndex + 1;
            _layer.IsVisible = _target.IsVisible;
            _beam.Opacity = _target.Opacity;
            _beam.TranslationX = _target.TranslationX; _beam.TranslationY = _target.TranslationY;
            _beam.Scale = _target.Scale; _beam.ScaleX = _target.ScaleX; _beam.ScaleY = _target.ScaleY;
            _beam.Rotation = _target.Rotation;
            if (_loaded && _parent is not null) _frame.Apply(GetRemoveNativeBorder(_target), GetInputHorizontalPadding(_target)); else _frame.Restore();
            ArrangeDecoration();
        }
        void ArrangeDecoration()
        {
            if (_parent is null || _arranging) return;
            _arranging = true; _layoutPasses++;
            try
            {
                var viewport = Viewport();
                var rect = new Rect(viewport.X, viewport.Y, Math.Max(0, viewport.Width), Math.Max(0, viewport.Height));
                ((IView)_layer).Measure(rect.Width, rect.Height);
                ((IView)_layer).Arrange(rect);
                _layer.RefreshLayout();
            }
            finally { _arranging = false; }
        }
        public object NativeDiagnostics()
        {
#if IOS
            static object[] Chain(UIKit.UIView? v)
            {
                var rows = new List<object>();
                for (; v is not null; v = v.Superview)
                    rows.Add(new { Type = v.GetType().Name, Frame = v.Frame.ToString(), Bounds = v.Bounds.ToString(), v.ClipsToBounds, v.Hidden, MasksToBounds = v.Layer.MasksToBounds });
                return rows.ToArray();
            }
            return new { ManagedTarget = _target.Bounds.ToString(), ManagedLayer = _layer.Bounds.ToString(), ManagedBeam = _beam.Bounds.ToString(), DrawingVisible, Target = Chain(_target.Handler?.PlatformView as UIKit.UIView), Layer = Chain(_layer.Handler?.PlatformView as UIKit.UIView), Beam = Chain(_beam.Handler?.PlatformView as UIKit.UIView), TargetInHost = TargetBounds().ToString(), Clip = Viewport().ToString() };
#elif ANDROID
            static object Tree(Android.Views.View? view)
            {
                if (view is null) return new { Missing = true };
                var children = view is Android.Views.ViewGroup group ? Enumerable.Range(0, group.ChildCount).Select(i => Tree(group.GetChildAt(i))).ToArray() : [];
                return new { Type = view.Class?.Name, view.Width, view.Height, view.Left, view.Top, Visibility = view.Visibility.ToString(), view.IsAttachedToWindow, view.IsHardwareAccelerated, Parent = view.Parent?.GetType().Name, Children = children };
            }
            return new { DrawingVisible, MeasureSignals = _measureSignals, LayoutPasses = _layoutPasses, Target = Tree(_target.Handler?.PlatformView as Android.Views.View), Layer = Tree(_layer.Handler?.PlatformView as Android.Views.View), Beam = _beam.Bounds.ToString(), Clip = Viewport().ToString() };
#else
            return new { Host = _parent?.GetType().Name };
#endif
        }
        public FeedbackSnapshot EffectiveAppearance() => new(_focused, _beam.IsActive, _beam.IsAnimating, _beam.LineEnabled,
            _beam.LineWidth, _beam.LengthRatio, _beam.CornerRadius, _beam.InnerGlowEnabled, _beam.OuterGlowEnabled);
        public DotMotion.Rendering.SurfaceSnapshot? Snapshot() => _beam.GetSurfaceSnapshot();
        public bool IsAligned() => _parent is not null &&
            Math.Abs(_beam.X + _layer.X + _beam.GlowPadding - TargetBounds().X) < .5 &&
            Math.Abs(_beam.Y + _layer.Y + _beam.GlowPadding - TargetBounds().Y) < .5 &&
            Math.Abs(_beam.Width - 2 * _beam.GlowPadding - _target.Width) < .5 &&
            Math.Abs(_beam.Height - 2 * _beam.GlowPadding - _target.Height) < .5;
        public void Dispose()
        {
            _disposed = true;
            _beam.IsAnimating = false; _beam.IsActive = false; Unmount();
            _target.Loaded -= Loaded; _target.Unloaded -= Unloaded; _target.ParentChanged -= ParentChanged;
            _target.PropertyChanged -= TargetChanged; _target.HandlerChanged -= HandlerChanged;
            _target.BindingContextChanged -= ContextChanged;
            if (InputFeedback.Supports(_target)) { _target.Focused -= FocusChanged; _target.Unfocused -= FocusChanged; }
            if (_clip is not null) _clip.PropertyChanged -= RadiusChanged;
            if (_shape is not null) _shape.PropertyChanged -= RadiusChanged;
            _clip = _shape = null;
            if (_target is Button b) { b.Pressed -= Pressed; b.Released -= Released; }
        }
    }

    // Native-only decoration: never participates in the host layout Children or Spacing.
    sealed class DecorationLayer : Layout
    {
        readonly Session _session; readonly Beam _beam;
        readonly RectangleGeometry _clip = new();
        public DecorationLayer(Session session, Beam beam) { _session = session; _beam = beam; Clip = _clip; Children.Add(beam); }
        Manager? _manager;
        // Native-only layers are not in the host Children collection. A same-sized
        // viewport can leave MAUI's cached child arrangement valid even when the
        // target moved/resized. Arrange our decoration directly; do not invalidate
        // the consumer layout on every scroll callback.
        public void RefreshLayout() => (_manager ??= new Manager(this)).ArrangeChildren(Bounds);
        protected override ILayoutManager CreateLayoutManager() => _manager ??= new Manager(this);
        sealed class Manager(DecorationLayer owner) : LayoutManager(owner)
        {
            public override Size Measure(double widthConstraint, double heightConstraint) => Size.Zero;
            public override Size ArrangeChildren(Rect bounds)
            {
                var target = owner._session.TargetBounds(); double p = owner._beam.GlowPadding;
                var rect = new Rect(target.X - owner.X - p, target.Y - owner.Y - p, Math.Max(0, target.Width) + 2*p, Math.Max(0, target.Height) + 2*p);
                var viewport = owner._session.Viewport();
                var clip = new Rect(viewport.X - owner.X, viewport.Y - owner.Y, Math.Max(0, viewport.Width), Math.Max(0, viewport.Height));
                if (owner._clip.Rect != clip) owner._clip.Rect = clip;
                ((IView)owner._beam).Measure(rect.Width, rect.Height);
                ((IView)owner._beam).Arrange(rect);
                return bounds.Size;
            }
        }
    }
}
