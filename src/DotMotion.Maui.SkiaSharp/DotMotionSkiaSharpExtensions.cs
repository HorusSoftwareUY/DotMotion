using DotMotion.Rendering;
using SkiaSharp.Views.Maui.Controls.Hosting;

namespace DotMotion;

/// <summary>Registers the direct SkiaSharp connector once for all DotMotion effects in an app.</summary>
public static class DotMotionSkiaSharpExtensions
{
    /// <summary>Initializes SkiaSharp and selects it as the app's DotMotion drawing host.</summary>
    public static MauiAppBuilder UseDotMotionSkiaSharp(this MauiAppBuilder builder)
    {
        builder.AddDotMotionRenderer<SkiaSharpSurfaceFactory>();
        builder.UseSkiaSharp();
#if IOS
        builder.ConfigureMauiHandlers(handlers => handlers.AddHandler<MetalDrawingView, MetalDrawingHandler>());
#endif
        return builder;
    }
}
