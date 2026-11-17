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
using var disposed = new SharedLightPainter();disposed.Dispose();disposed.Dispose();
using var surface=SKSurface.Create(new SKImageInfo(100,100));surface.Canvas.Clear(SKColors.Transparent);
disposed.Draw(surface.Canvas,100,100,1);
Console.WriteLine("PASS repeated disposal and late draw do not access disposed paints.");
