using Microsoft.Maui.Controls;

namespace DotMotion.Rendering;

/// <summary>A transparent, non-interactive drawing host. Does not own its drawing.</summary>
public interface IDotMotionSurface : IDisposable
{
    /// <summary>The MAUI view to place over the existing content.</summary>
    View View { get; }
    /// <summary>Requests a repaint, not a guarantee of a presented frame.</summary>
    void RequestFrame();
    /// <summary>Copies passive counters from actual drawing callbacks.</summary>
    SurfaceSnapshot Snapshot();
}

/// <summary>Creates hosts for the engine selected once in MauiProgram.</summary>
public interface IDotMotionSurfaceFactory
{
    /// <summary>Creates a fresh surface. The caller retains ownership of the drawing.</summary>
    IDotMotionSurface Create(IDotMotionDrawing drawing);
}

/// <summary>Observed callbacks, not presentation FPS or GPU execution timings.</summary>
/// <param name="Renderer">The connector that created the surface.</param>
/// <param name="Backend">Last observed backend: Metal, OpenGL, Vulkan, Raster, or NotDrawn.</param>
/// <param name="DrawCalls">Number of actual drawing callbacks.</param>
/// <param name="PixelWidth">Last callback's pixel width.</param>
/// <param name="PixelHeight">Last callback's pixel height.</param>
/// <param name="Scale">Last callback's pixels per MAUI unit.</param>
public sealed record SurfaceSnapshot(string Renderer, string Backend, long DrawCalls,
    double PixelWidth, double PixelHeight, double Scale);
