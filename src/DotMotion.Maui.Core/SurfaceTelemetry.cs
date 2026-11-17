using SkiaSharp;

namespace DotMotion.Rendering;

/// <summary>Passive, thread-safe callback counters shared by the connectors.</summary>
public sealed class SurfaceTelemetry(string renderer)
{
    readonly object _gate = new();
    long _calls;
    string _backend = "NotDrawn";
    double _width, _height, _scale;

    /// <summary>Records an actual surface without frame logging, timers or file writes.</summary>
    public void Record(SKSurface surface, double width, double height, double scale)
    {
        lock (_gate)
        {
            _backend = surface.Context?.Backend.ToString() ?? "Raster";
            _calls++; _width = width; _height = height; _scale = scale;
        }
    }

    /// <summary>Returns the latest observation without requesting a repaint.</summary>
    public SurfaceSnapshot Snapshot()
    {
        lock (_gate) return new(renderer, _backend, _calls, _width, _height, _scale);
    }
}
