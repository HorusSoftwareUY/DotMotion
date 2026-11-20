using Microsoft.Extensions.DependencyInjection;
using Microsoft.Maui.Hosting;

namespace DotMotion.Rendering;

/// <summary>Shared registration used by connectors.</summary>
public static class DotMotionRendererRegistration
{
    /// <summary>Registers one engine per app. Repeating the same registration is harmless.</summary>
    public static MauiAppBuilder AddDotMotionRenderer<T>(this MauiAppBuilder builder)
        where T : class, IDotMotionSurfaceFactory
    {
        ArgumentNullException.ThrowIfNull(builder);
        var registrations = builder.Services.Where(x => x.ServiceType == typeof(IDotMotionSurfaceFactory)).ToArray();
        if (registrations.Any(x => x.ImplementationType != typeof(T)))
            throw new InvalidOperationException("Choose one DotMotion renderer per app: UseDotMotionSkiaSharp() or UseDotMotionDrawnUI().");
        if (registrations.Length == 0) builder.Services.AddSingleton<IDotMotionSurfaceFactory, T>();
        return builder;
    }
}
