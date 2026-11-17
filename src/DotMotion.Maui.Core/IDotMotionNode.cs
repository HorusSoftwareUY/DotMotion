using Microsoft.Maui.Controls;
using SkiaSharp;
namespace DotMotion.Rendering;

/// <summary>Effect callback in a drawn node's local pixel bounds. True requests another frame.</summary>
public delegate bool DotMotionNodeDraw(SKCanvas canvas, double pixelWidth, double pixelHeight, double scale);

/// <summary>Connector adapter for existing drawn nodes; owns only its decoration.</summary>
public interface IDotMotionNode : IDisposable
{
    /// <summary>Raised on the UI dispatcher when shape, interaction or visibility changes.</summary>
    event EventHandler? Changed;
    /// <summary>Raised when the underlying node is destroyed.</summary>
    event EventHandler? Destroyed;
    /// <summary>Current uniform radius in logical units, or null when unknown.</summary>
    double? CornerRadius { get; }
    /// <summary>Actual editor focus.</summary>
    bool IsFocused { get; }
    /// <summary>Actual button pressure.</summary>
    bool IsPressed { get; }
    /// <summary>Node and host are available for drawing.</summary>
    bool IsVisible { get; }
    /// <summary>Host is on the active page and in the foreground.</summary>
    bool IsForeground { get; }
    /// <summary>Invalidate the existing canvas without creating a surface.</summary>
    void RequestFrame();
    /// <summary>Passive callback observations, not FPS.</summary>
    SurfaceSnapshot Snapshot();
}

/// <summary>Optional connector service. BorderBeam does not reference DrawnUI types.</summary>
public interface IDotMotionNodeFactory
{
    /// <summary>Whether this connector supports the target and its shape.</summary>
    bool Supports(BindableObject target);
    /// <summary>Attach to the existing drawing tree, without replacing its parent or handler.</summary>
    IDotMotionNode Create(BindableObject target, DotMotionNodeDraw draw);
}
