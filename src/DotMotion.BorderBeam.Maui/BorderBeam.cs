using System.Collections.ObjectModel;
using System.Collections.Specialized;
using System.ComponentModel;
using System.Diagnostics;
using System.Runtime.CompilerServices;
using Microsoft.Maui.Controls.Shapes;

namespace DotMotion;

/// <summary>
/// Envuelve contenido MAUI existente. La luz es decorativa e independiente de sus gestos.
/// Las propiedades visuales pueden configurarse directamente en XAML o mediante bindings.
/// </summary>
public sealed partial class BorderBeam : ContentView
{
    readonly ContentOverlayLayout _root;
    readonly ContentPresenter _presenter;
    readonly LightTimeline _timeline = new();
    readonly Stopwatch _clock = new();
    LightAppearance _appearance = new();
    SKColor[]? _colorSnapshot;
    SharedLightPainter? _painter;
    Func<SharedLightPainter, IDotMotionSurface>? _surfaceFactory;
    IDotMotionSurface? _surface;
    IDispatcherTimer? _timer;
    Page? _page;
    Window? _window;
    View? _observedContent;
    BindableObject? _observedShape, _observedClip;
    ObservableCollection<Color>? _observedColors;
    bool _attached, _pageVisible = true, _foreground = true;
    double _last;

    /// <summary>Crea un contenedor MAUI con luz decorativa y contenido nativo interactivo.</summary>
    public BorderBeam()
    {
        _presenter = new ContentPresenter { Margin = new Thickness(GlowPadding) };
        _root = new ContentOverlayLayout(_presenter) { SafeAreaEdges = SafeAreaEdges.None };
        _root.Add(_presenter);
        ControlTemplate = new ControlTemplate(() => _root);
        Loaded += Attach;
        Unloaded += Detach;
        SizeChanged += (_, _) => PublishFrame();
        HandlerChanging += InteractionHandlerChanging;
        HandlerChanged += (_, _) => { if (_attached) WireInteraction(); };
    }

    // Propiedades booleanas y numéricas notifican al pintor sin reconstruir el anfitrión.
    static BindableProperty Flag(string name, bool initial) => BindableProperty.Create(name, typeof(bool), typeof(BorderBeam), initial,
        propertyChanged: (v, _, _) => ((BorderBeam)v).Configure());
    static BindableProperty Number(string name, double initial, double min, double max) => BindableProperty.Create(name, typeof(double), typeof(BorderBeam), initial,
        validateValue: (_, v) => v is double d && double.IsFinite(d) && d >= min && d <= max,
        propertyChanged: (v, _, _) => ((BorderBeam)v).Configure());

    /// <summary>Propiedad enlazable: Activa o desvanece la decoración sin modificar el contenido nativo; Input conserva un contorno estático de foco.</summary>
    public static readonly BindableProperty IsActiveProperty = BindableProperty.Create(nameof(IsActive), typeof(bool), typeof(BorderBeam), true,
        propertyChanged: (v, _, n) => { var e = (BorderBeam)v; e._timeline.SetActive((bool)n, e.ReducedMotion); e.Configure(); });
    /// <summary>Propiedad enlazable: Permite recorrido y respiración; False conserva el cuadro visible.</summary>
    public static readonly BindableProperty IsAnimatingProperty = BindableProperty.Create(nameof(IsAnimating), typeof(bool), typeof(BorderBeam), true,
        propertyChanged: (v, _, _) => ((BorderBeam)v).Refresh());
    /// <summary>Propiedad enlazable: Paleta predefinida. Colors no vacío tiene prioridad.</summary>
    public static readonly BindableProperty PaletteProperty = BindableProperty.Create(nameof(Palette), typeof(BorderBeamPalette), typeof(BorderBeam), BorderBeamPalette.Spectrum,
        validateValue: (_, v) => Enum.IsDefined((BorderBeamPalette)v), propertyChanged: (v, _, _) => ((BorderBeam)v).InvalidateColors());
    // Colección propia por instancia. Vacía usa Palette; con colores utiliza el gradiente propio.
    /// <summary>Propiedad enlazable: Colores MAUI propios, independientes por instancia. Vaciar vuelve a Palette.</summary>
    public static readonly BindableProperty ColorsProperty = BindableProperty.Create(nameof(Colors), typeof(ObservableCollection<Color>), typeof(BorderBeam),
        defaultValueCreator: _ => new ObservableCollection<Color>(), propertyChanged: (v, _, _) => { var e = (BorderBeam)v; if (e._attached) e.ObserveColors(); e.InvalidateColors(); });
    /// <summary>Propiedad enlazable: Muestra u oculta la línea nítida, sin apagar los halos.</summary>
    public static readonly BindableProperty LineEnabledProperty = Flag(nameof(LineEnabled), true);
    /// <summary>Propiedad enlazable: Muestra u oculta el resplandor interior.</summary>
    public static readonly BindableProperty InnerGlowEnabledProperty = Flag(nameof(InnerGlowEnabled), true);
    /// <summary>Propiedad enlazable: Muestra u oculta el halo exterior.</summary>
    public static readonly BindableProperty OuterGlowEnabledProperty = Flag(nameof(OuterGlowEnabled), true);
    /// <summary>Propiedad enlazable: Radio uniforme en dp. -1 infiere un clip uniforme o el radio nativo del hijo directo; fallback 24.</summary>
    public static readonly BindableProperty CornerRadiusProperty = Number(nameof(CornerRadius), -1, -1, 512);
    /// <summary>Propiedad enlazable: Grosor en dp, entre 0 y 24. Valor inicial 1.</summary>
    public static readonly BindableProperty LineWidthProperty = Number(nameof(LineWidth), LightDefaults.LineWidth, 0, 24);
    /// <summary>Propiedad enlazable: Opacidad de la línea en reposo, entre 0 y 1. Valor inicial 0.55.</summary>
    public static readonly BindableProperty LineOpacityProperty = Number(nameof(LineOpacity), LightDefaults.LineOpacity, 0, 1);
    /// <summary>Propiedad enlazable: Fracción iluminada del perímetro, entre 0 y 1. Valor inicial 0.47; 1 ilumina todo el contorno sin extremos.</summary>
    public static readonly BindableProperty LengthRatioProperty = Number(nameof(LengthRatio), LightDefaults.LengthRatio, 0, 1);
    /// <summary>Propiedad enlazable: Segundos por vuelta, entre 0.1 y 120. Valor inicial 2.6.</summary>
    public static readonly BindableProperty DurationProperty = Number(nameof(Duration), LightDefaults.Duration, .1, 120);
    /// <summary>Propiedad enlazable: Profundidad interior base en dp, entre 0 y 512. Valor inicial 16.</summary>
    public static readonly BindableProperty InnerGlowSizeProperty = Number(nameof(InnerGlowSize), LightDefaults.InnerGlowSize, 0, 512);
    /// <summary>Propiedad enlazable: Intensidad interior máxima, entre 0 y 1. Valor inicial 0.55.</summary>
    public static readonly BindableProperty InnerGlowOpacityProperty = Number(nameof(InnerGlowOpacity), LightDefaults.InnerGlowOpacity, 0, 1);
    /// <summary>Propiedad enlazable: Tamaño exterior en dp, entre 0 y 128. Valor inicial 4.</summary>
    public static readonly BindableProperty OuterGlowSizeProperty = Number(nameof(OuterGlowSize), LightDefaults.OuterGlowSize, 0, 128);
    /// <summary>Propiedad enlazable: Intensidad exterior máxima, entre 0 y 1. Valor inicial 0.16.</summary>
    public static readonly BindableProperty OuterGlowOpacityProperty = Number(nameof(OuterGlowOpacity), LightDefaults.OuterGlowOpacity, 0, 1);
    /// <summary>Propiedad enlazable: Amplitud de respiración entre 0 y 1. Cero la desactiva y es el valor inicial.</summary>
    public static readonly BindableProperty PulseAmountProperty = Number(nameof(PulseAmount), LightDefaults.PulseAmount, 0, 1);
    /// <summary>Propiedad enlazable: Segundos por respiración, entre 0.1 y 120. Valor inicial 4.8.</summary>
    public static readonly BindableProperty PulseDurationProperty = Number(nameof(PulseDuration), LightDefaults.PulseDuration, .1, 120);
    // Espacio estable: activar/desactivar el halo no redimensiona el contenido.
    /// <summary>Propiedad enlazable: Espacio estable reservado alrededor del contenido, entre 0 y 256 dp. Valor inicial 8.</summary>
    public static readonly BindableProperty GlowPaddingProperty = Number(nameof(GlowPadding), LightDefaults.GlowPadding, 0, 256);

    /// <summary>Activa o desvanece la decoración sin modificar el contenido nativo; Input conserva un contorno estático de foco.</summary>
    public bool IsActive { get => (bool)GetValue(IsActiveProperty); set => SetValue(IsActiveProperty, value); }
    /// <summary>Permite recorrido y respiración; False conserva el cuadro visible.</summary>
    public bool IsAnimating { get => (bool)GetValue(IsAnimatingProperty); set => SetValue(IsAnimatingProperty, value); }
    /// <summary>Paleta predefinida. Colors no vacío tiene prioridad.</summary>
    public BorderBeamPalette Palette { get => (BorderBeamPalette)GetValue(PaletteProperty); set => SetValue(PaletteProperty, value); }
    /// <summary>Colores MAUI propios, independientes por instancia. Vaciar vuelve a Palette.</summary>
    public ObservableCollection<Color> Colors { get => (ObservableCollection<Color>)GetValue(ColorsProperty); set => SetValue(ColorsProperty, value); }
    /// <summary>Muestra u oculta la línea nítida, sin apagar los halos.</summary>
    public bool LineEnabled { get => (bool)GetValue(LineEnabledProperty); set => SetValue(LineEnabledProperty, value); }
    /// <summary>Muestra u oculta el resplandor interior.</summary>
    public bool InnerGlowEnabled { get => (bool)GetValue(InnerGlowEnabledProperty); set => SetValue(InnerGlowEnabledProperty, value); }
    /// <summary>Muestra u oculta el halo exterior.</summary>
    public bool OuterGlowEnabled { get => (bool)GetValue(OuterGlowEnabledProperty); set => SetValue(OuterGlowEnabledProperty, value); }
    /// <summary>Radio uniforme en dp. -1 infiere un clip uniforme o el radio nativo del hijo directo; fallback 24.</summary>
    public double CornerRadius { get => (double)GetValue(CornerRadiusProperty); set => SetValue(CornerRadiusProperty, value); }
    /// <summary>Grosor en dp, entre 0 y 24. Valor inicial 1.</summary>
    public double LineWidth { get => (double)GetValue(LineWidthProperty); set => SetValue(LineWidthProperty, value); }
    /// <summary>Opacidad de la línea en reposo, entre 0 y 1.</summary>
    public double LineOpacity { get => (double)GetValue(LineOpacityProperty); set => SetValue(LineOpacityProperty, value); }
    /// <summary>Fracción iluminada del perímetro, entre 0 y 1.</summary>
    public double LengthRatio { get => (double)GetValue(LengthRatioProperty); set => SetValue(LengthRatioProperty, value); }
    /// <summary>Segundos por vuelta, entre 0.1 y 120. Valor inicial 2.6.</summary>
    public double Duration { get => (double)GetValue(DurationProperty); set => SetValue(DurationProperty, value); }
    /// <summary>Profundidad interior base en dp, entre 0 y 512. Valor inicial 16.</summary>
    public double InnerGlowSize { get => (double)GetValue(InnerGlowSizeProperty); set => SetValue(InnerGlowSizeProperty, value); }
    /// <summary>Intensidad interior máxima, entre 0 y 1. Valor inicial 0.55.</summary>
    public double InnerGlowOpacity { get => (double)GetValue(InnerGlowOpacityProperty); set => SetValue(InnerGlowOpacityProperty, value); }
    /// <summary>Tamaño exterior en dp, entre 0 y 128. Valor inicial 4.</summary>
    public double OuterGlowSize { get => (double)GetValue(OuterGlowSizeProperty); set => SetValue(OuterGlowSizeProperty, value); }
    /// <summary>Intensidad exterior máxima, entre 0 y 1. Valor inicial 0.16.</summary>
    public double OuterGlowOpacity { get => (double)GetValue(OuterGlowOpacityProperty); set => SetValue(OuterGlowOpacityProperty, value); }
    /// <summary>Amplitud de respiración entre 0 y 1. Cero la desactiva y es el valor inicial.</summary>
    public double PulseAmount { get => (double)GetValue(PulseAmountProperty); set => SetValue(PulseAmountProperty, value); }
    /// <summary>Segundos por respiración, entre 0.1 y 120. Valor inicial 4.8.</summary>
    public double PulseDuration { get => (double)GetValue(PulseDurationProperty); set => SetValue(PulseDurationProperty, value); }
    /// <summary>Espacio estable reservado alrededor del contenido, entre 0 y 256 dp. Valor inicial 8.</summary>
    public double GlowPadding { get => (double)GetValue(GlowPaddingProperty); set => SetValue(GlowPaddingProperty, value); }
    /// <summary>Passive observations of the selected drawing host; not presentation FPS.</summary>
    public SurfaceSnapshot? GetSurfaceSnapshot() => _surface?.Snapshot();

    internal LightAppearance EffectiveAppearance => _appearance;
    internal bool HasRunningClock => _timer?.IsRunning == true;
    internal DrawMeasurements? Measurements => _painter?.Measurements;
    bool ReducedMotion => MotionPreferences.IsReduceMotionEnabled();

    void InvalidateColors() { _colorSnapshot = null; Configure(); }
    void ObserveColors()
    {
        if (_observedColors is not null) _observedColors.CollectionChanged -= ColorsChanged;
        _observedColors = Colors;
        if (_observedColors is not null) _observedColors.CollectionChanged += ColorsChanged;
    }
    // Como las demás colecciones de UI MAUI, editar Colors desde el hilo de interfaz.
    void ColorsChanged(object? sender, NotifyCollectionChangedEventArgs e) => InvalidateColors();
    SKColor[] ResolveColors()
    {
        if (Colors is { Count: > 0 })
            return Colors.Where(c => c is not null).Select(c => new SKColor(
                (byte)Math.Clamp(Math.Round(c.Red * 255), 0, 255), (byte)Math.Clamp(Math.Round(c.Green * 255), 0, 255),
                (byte)Math.Clamp(Math.Round(c.Blue * 255), 0, 255), (byte)Math.Clamp(Math.Round(c.Alpha * 255), 0, 255))).ToArray();
        return PaletteCatalog.Find(Palette).Colors.Select(SKColor.Parse).ToArray();
    }
    void Configure()
    {
        if (_root is null) return;
        _presenter.Margin = new Thickness(GlowPadding);
        _colorSnapshot ??= ResolveColors();
        _appearance = new LightAppearance
        {
            Radius = ResolveRadius(), Colors = _colorSnapshot,
            LineEnabled = LineEnabled, InnerGlowEnabled = InnerGlowEnabled, OuterGlowEnabled = OuterGlowEnabled,
            LineWidth = LineWidth, LineOpacity = LineOpacity, LengthRatio = LengthRatio, InnerGlowSize = InnerGlowSize, InnerGlowOpacity = InnerGlowOpacity,
            OuterGlowSize = OuterGlowSize, OuterGlowOpacity = OuterGlowOpacity,
            PulseAmount = PulseAmount, PulseDuration = PulseDuration, Padding = GlowPadding,
        };
        _appearance = InputFocusAppearance.Resolve(_appearance, IsInputFocused, IsActive, FocusLineWidth);
        Refresh();
    }
    void Rebuild()
    {
        if (_root is null || !_attached) return;
        ReleaseSurface();
        _painter = new SharedLightPainter();
        var factory = Handler?.MauiContext?.Services.GetService<IDotMotionSurfaceFactory>();
        _surface = _surfaceFactory?.Invoke(_painter) ?? factory?.Create(_painter)
            ?? throw new InvalidOperationException("BorderBeam needs a drawing connector. Install HorusStudio.DotMotion.Maui.SkiaSharp and call UseDotMotionSkiaSharp(), or install HorusStudio.DotMotion.Maui.DrawnUI and call UseDotMotionDrawnUI().");
        _surface.View.ZIndex = 1;
        _root.Add(_surface.View);
        Configure();
    }
    // Punto interno de diagnóstico. No es parte de la API pública ni del XAML consumidor.
    internal void SetSurfaceFactory(Func<SharedLightPainter, IDotMotionSurface>? factory)
    {
        _surfaceFactory = factory;
        Rebuild();
    }
    double ResolveRadius() => CornerRadius >= 0 ? CornerRadius : UniformCornerRadius.Resolve(Content, 24);
    void PublishFrame()
    {
        _painter?.SetFrame(new(_timeline.RotationProgress, _timeline.PulseProgress * PulseDuration, IsInputFocused && !IsActive ? 1 : _timeline.Opacity, _appearance));
        _surface?.RequestFrame();
    }
    void Refresh()
    {
        if (!_appearance.HasVisibleLight) _timeline.FinishFade();
        bool run = _attached && _pageVisible && _foreground && IsVisible && _appearance.HasVisibleLight &&
            (_timeline.IsFading || IsActive && IsAnimating && !IsInputFocused && !ReducedMotion);
        if (run)
        {
            if (_timer is null) { _timer = Dispatcher.CreateTimer(); _timer.Interval = TimeSpan.FromMilliseconds(1000d / 60); _timer.Tick += Tick; }
            if (!_timer.IsRunning) { _clock.Restart(); _last = 0; _timer.Start(); }
        }
        else { _timer?.Stop(); _clock.Stop(); }
        PublishFrame();
    }
    void Tick(object? s, EventArgs e)
    {
        double now = _clock.Elapsed.TotalSeconds;
        _timeline.Advance(now - _last, IsAnimating && !IsInputFocused, ReducedMotion, Duration, PulseDuration, !IsInputFocused);
        _last = now;
        PublishFrame();
        if (!_timeline.IsFading && (!IsActive || !IsAnimating || IsInputFocused || ReducedMotion)) Refresh();
    }
    void Attach(object? s, EventArgs e)
    {
        if (_attached) return;
        _timeline.FinishFade();
        _attached = true; _foreground = _pageVisible = true;
        _page = null;
        Element? ancestor = Parent;
        while (ancestor is not null && ancestor is not Page) ancestor = ancestor.Parent;
        _page = ancestor as Page; _window = Window;
        if (_page is not null) { _page.Appearing += Appearing; _page.Disappearing += Disappearing; }
        if (_window is not null) { _window.Stopped += Stopped; _window.Resumed += Resumed; }
        ObserveContent(); ObserveColors(); WireInteraction(); _colorSnapshot = null; Rebuild();
    }
    void Detach(object? s, EventArgs e)
    {
        _attached = false; UnwireInteraction(); _timeline.FinishFade(); Refresh();
        if (_timer is not null) { _timer.Tick -= Tick; _timer = null; }
        if (_page is not null) { _page.Appearing -= Appearing; _page.Disappearing -= Disappearing; _page = null; }
        if (_window is not null) { _window.Stopped -= Stopped; _window.Resumed -= Resumed; _window = null; }
        if (_observedContent is not null) { _observedContent.PropertyChanged -= ContentChanged; _observedContent = null; }
        if (_observedShape is not null) { _observedShape.PropertyChanged -= ShapeChanged; _observedShape = null; }
        if (_observedClip is not null) { _observedClip.PropertyChanged -= ShapeChanged; _observedClip = null; }
        if (_observedColors is not null) { _observedColors.CollectionChanged -= ColorsChanged; _observedColors = null; }
        ReleaseSurface();
    }
    internal void ReleaseAttachedDecoration() => Detach(this, EventArgs.Empty);

    void ReleaseSurface()
    {
        if (_surface is not null) { _root.Remove(_surface.View); _surface.Dispose(); _surface = null; }
        _painter?.Dispose(); _painter = null;
    }
    void ObserveShape()
    {
        if (_observedShape is not null) _observedShape.PropertyChanged -= ShapeChanged;
        if (_observedClip is not null) _observedClip.PropertyChanged -= ShapeChanged;
        _observedShape = (Content as Border)?.StrokeShape as BindableObject;
        if (_observedShape is not null) _observedShape.PropertyChanged += ShapeChanged;
        _observedClip = Content?.Clip;
        if (_observedClip is not null) _observedClip.PropertyChanged += ShapeChanged;
    }
    void ObserveContent()
    {
        if (_observedContent is not null) _observedContent.PropertyChanged -= ContentChanged;
        _observedContent = Content;
        if (_observedContent is not null) _observedContent.PropertyChanged += ContentChanged;
        ObserveShape();
    }
    void ShapeChanged(object? s, PropertyChangedEventArgs e) { if (e.PropertyName is "CornerRadius" or "Rect") Configure(); }
    void ContentChanged(object? s, PropertyChangedEventArgs e)
    {
        if (e.PropertyName is "StrokeShape" or "Clip") { ObserveShape(); Configure(); }
        else if (e.PropertyName is "CornerRadius" or "Rect") Configure();
        else if (e.PropertyName is nameof(IsEnabled) or nameof(IsVisible)) ResetPress();
    }
    void Appearing(object? s, EventArgs e) { _pageVisible = true; Refresh(); }
    void Disappearing(object? s, EventArgs e) { ResetPress(); _pageVisible = false; _timeline.FinishFade(); Refresh(); }
    void Stopped(object? s, EventArgs e) { ResetPress(); _foreground = false; _timeline.FinishFade(); Refresh(); }
    void Resumed(object? s, EventArgs e) { _foreground = true; Refresh(); }
    /// <inheritdoc />
    protected override void OnPropertyChanged([CallerMemberName] string? propertyName = null)
    {
        base.OnPropertyChanged(propertyName);
        if (_root is null) return;
        if (propertyName == nameof(IsVisible)) { if (!IsVisible) ResetPress(); Refresh(); }
        if (propertyName == nameof(Content)) { ObserveContent(); WireInteraction(); Configure(); }
        if (propertyName == nameof(IsEnabled)) { if (!IsEnabled) ResetPress(); UpdateInputFocus(); }
    }
}
