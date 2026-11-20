#if IOS
using Microsoft.Maui.Handlers;
using SkiaSharp.Views.iOS;
using UIKit;

namespace DotMotion.Rendering;

// SKGLView's standard iOS handler uses deprecated OpenGL. This small adapter hosts
// SkiaSharp's Metal view so the two accelerated paths both use Metal on iOS.
internal sealed class MetalDrawingSurface : IDotMotionSurface
{
    readonly MetalDrawingView _view;
    public MetalDrawingSurface(IDotMotionDrawing painter)
    {
        _view = new MetalDrawingView(painter) { InputTransparent = true };
        _view.Loaded += Loaded;
    }
    public View View => _view;
    void Loaded(object? sender, EventArgs e) => RequestFrame();
    public SurfaceSnapshot Snapshot() => _view.Telemetry.Snapshot();
    public void RequestFrame() => (_view.Handler as MetalDrawingHandler)?.InvalidateSurface();
    public void Dispose() { _view.Loaded -= Loaded; _view.Handler?.DisconnectHandler(); }
}

internal sealed class MetalDrawingView(IDotMotionDrawing painter) : View
{
    public IDotMotionDrawing Painter { get; } = painter;
    public SurfaceTelemetry Telemetry { get; } = new("SkiaSharp");
}

internal sealed class MetalDrawingHandler : ViewHandler<MetalDrawingView, SKMetalView>
{
    public static readonly IPropertyMapper<MetalDrawingView, MetalDrawingHandler> Mapper = new PropertyMapper<MetalDrawingView, MetalDrawingHandler>(ViewHandler.ViewMapper);
    public MetalDrawingHandler() : base(Mapper) { }
    protected override SKMetalView CreatePlatformView()
    {
        var view = new SKMetalView
        {
            Paused = true, EnableSetNeedsDisplay = true, Opaque = false,
            BackgroundColor = UIColor.Clear, UserInteractionEnabled = false,
            ContentScaleFactor = (nfloat)DeviceDisplay.Current.MainDisplayInfo.Density,
        };
        view.Layer.Opaque = false;
        return view;
    }
    protected override void ConnectHandler(SKMetalView platformView)
    {
        base.ConnectHandler(platformView); platformView.PaintSurface += Paint;
    }
    protected override void DisconnectHandler(SKMetalView platformView)
    {
        platformView.Paused = true; platformView.PaintSurface -= Paint;
        base.DisconnectHandler(platformView);
    }
    void Paint(object? sender, SKPaintMetalSurfaceEventArgs e)
    {
        e.Surface.Canvas.Clear(SKColors.Transparent);
        double scale = VirtualView.Width > 0 ? e.BackendRenderTarget.Width / VirtualView.Width : (double)PlatformView.ContentScaleFactor;
        VirtualView.Painter.Draw(e.Surface.Canvas, e.BackendRenderTarget.Width, e.BackendRenderTarget.Height, scale);
        VirtualView.Telemetry.Record(e.Surface, e.BackendRenderTarget.Width, e.BackendRenderTarget.Height, scale);
    }
    public void InvalidateSurface() => PlatformView?.SetNeedsDisplay();
}

#endif
