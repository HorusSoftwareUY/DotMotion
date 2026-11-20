using SkiaSharp;

namespace DotMotion.Rendering;

/// <summary>A drawing shared by SkiaSharp and DrawnUI hosts. Owns its drawing resources.</summary>
public interface IDotMotionDrawing
{
    /// <summary>Draws using pixel dimensions and pixels per MAUI unit.</summary>
    void Draw(SKCanvas canvas, double pixelWidth, double pixelHeight, double scale);
}
