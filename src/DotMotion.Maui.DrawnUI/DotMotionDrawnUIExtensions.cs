using DotMotion.Rendering;
using DrawnUi;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;
using DrawnUi.Draw;

namespace DotMotion;

/// <summary>Registers the DrawnUI connector once for all DotMotion effects in an app.</summary>
public static class DotMotionDrawnUIExtensions
{
    /// <summary>Selects DrawnUI. Set initializeDrawnUI=false if the app already calls UseDrawnUi.</summary>
    public static MauiAppBuilder UseDotMotionDrawnUI(this MauiAppBuilder builder, bool initializeDrawnUI = true)
    {
        builder.AddDotMotionRenderer<DrawnUISurfaceFactory>();
        builder.Services.TryAddSingleton<IDotMotionNodeFactory, DrawnUINodeFactory>();
        if (initializeDrawnUI) builder.UseDrawnUi();
        // Isolate only DotMotion's private Canvas; ordinary ContentViews and other
        // DrawnUI canvases keep the application's handlers and mappings.
        builder.ConfigureMauiHandlers(handlers => handlers.AddHandler<
            DrawnDrawingSurface.UiNotificationCanvas, UiNotificationCanvasHandler>());
        return builder;
    }
}
