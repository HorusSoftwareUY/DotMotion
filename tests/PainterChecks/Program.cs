global using SkiaSharp;
using DotMotion;
using DotMotion.PerformanceBaseline;

int comparisons = 0;
foreach (int density in new[] { 1, 2, 3 })
foreach (double ratio in new[] { .5, 1.0 })
foreach (bool transparentStops in new[] { false, true })
{
    using var baseline = new BaselineLightPainter();
    using var optimized = new SharedLightPainter();
    foreach (int layers in Enumerable.Range(0,8))
    foreach (double opacity in new[] { .25, 1.0, .5, 0.0 })
    {
        var appearance = new LightAppearance {
            LineEnabled = (layers&1)!=0, InnerGlowEnabled = (layers&2)!=0, OuterGlowEnabled = (layers&4)!=0,
            LengthRatio = ratio, Radius = layers%2==0 ? 12 : 24,
            Colors = transparentStops ? [SKColors.Cyan.WithAlpha(0), SKColors.Magenta.WithAlpha(110), SKColors.White]
                : [SKColors.Cyan,SKColors.Magenta,SKColors.Orange] };
        var frame = new LightFrame(.21,1.2,opacity,appearance);
        using var a = SKSurface.Create(new SKImageInfo(220*density,110*density,SKColorType.Rgba8888,SKAlphaType.Premul));
        using var b = SKSurface.Create(new SKImageInfo(220*density,110*density,SKColorType.Rgba8888,SKAlphaType.Premul));
        a.Canvas.Clear(SKColors.Transparent);b.Canvas.Clear(SKColors.Transparent);
        baseline.SetFrame(frame);optimized.SetFrame(frame);
        int saves=b.Canvas.SaveCount;
        baseline.Draw(a.Canvas,220*density,110*density,density);
        optimized.Draw(b.Canvas,220*density,110*density,density);
        if (b.Canvas.SaveCount!=saves)throw new Exception("Painter changed the caller's save stack");
        using var ai=a.Snapshot();using var bi=b.Snapshot();
        using var ab=SKBitmap.FromImage(ai);using var bb=SKBitmap.FromImage(bi);
        if (!ab.Bytes.SequenceEqual(bb.Bytes))
            throw new Exception($"Pixels changed: density={density}, ratio={ratio}, transparent={transparentStops}, layers={layers}, opacity={opacity}");
        comparisons++;
    }
}
Console.WriteLine($"PASS {comparisons} frames pixel-identical to the preview.4 painter, including complete opacity and fades.");

var lineAndGlows = new LightAppearance
{
    Radius = 12, Padding = 20, LineWidth = 4, LengthRatio = 1,
    InnerGlowSize = 16, InnerGlowOpacity = .55,
    OuterGlowSize = 4, OuterGlowOpacity = .16,
    Colors = [SKColors.White],
};
using var solidLine = Render(lineAndGlows with { LineOpacity = 1, InnerGlowEnabled = false, OuterGlowEnabled = false });
using var halfLine = Render(lineAndGlows with { LineOpacity = .5, InnerGlowEnabled = false, OuterGlowEnabled = false });
if (solidLine.GetPixel(110, 21).Alpha != 255 || Math.Abs(halfLine.GetPixel(110, 21).Alpha - 128) > 1)
    throw new Exception("Line opacity did not scale the resting trace");
using var transparentLine = Render(lineAndGlows with { LineOpacity = 0 });
using var hiddenLine = Render(lineAndGlows with { LineEnabled = false });
using var fullLineAndGlows = Render(lineAndGlows with { LineOpacity = 1 });
if (!transparentLine.Bytes.SequenceEqual(hiddenLine.Bytes))
    throw new Exception("Zero opacity did not preserve the same glows as a hidden line");
foreach (int y in new[] { 17, 29 })
{
    SKColor glow = transparentLine.GetPixel(110, y);
    if (glow.Alpha == 0 || glow != fullLineAndGlows.GetPixel(110, y))
        throw new Exception("Line opacity affected the inner or outer glow");
}
Console.WriteLine("PASS resting line opacity is independent of both glows.");

using var disposed = new SharedLightPainter();disposed.Dispose();disposed.Dispose();
using var surface=SKSurface.Create(new SKImageInfo(100,100));surface.Canvas.Clear(SKColors.Transparent);
disposed.Draw(surface.Canvas,100,100,1);
Console.WriteLine("PASS repeated disposal and late draw do not access disposed paints.");

static SKBitmap Render(LightAppearance appearance)
{
    using var painter = new SharedLightPainter();
    using var canvas = SKSurface.Create(new SKImageInfo(220, 110));
    canvas.Canvas.Clear(SKColors.Transparent);
    painter.SetFrame(new LightFrame(.21, 1.2, 1, appearance));
    painter.Draw(canvas.Canvas, 220, 110, 1);
    using var image = canvas.Snapshot();
    return SKBitmap.FromImage(image);
}
