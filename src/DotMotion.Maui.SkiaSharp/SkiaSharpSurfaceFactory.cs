namespace DotMotion.Rendering;

/// <summary>Shared direct SkiaSharp host. iOS uses Metal; Android uses OpenGL.</summary>
public sealed class SkiaSharpSurfaceFactory : IDotMotionSurfaceFactory
{
    /// <inheritdoc />
    public IDotMotionSurface Create(IDotMotionDrawing drawing) => CreateSurface(true, drawing);

    internal static IDotMotionSurface CreateSurface(bool accelerated, IDotMotionDrawing drawing)
    {
        ArgumentNullException.ThrowIfNull(drawing);
#if IOS
        if (accelerated) return new MetalDrawingSurface(drawing);
#endif
        return new SkiaDrawingSurface(accelerated, drawing);
    }
}
