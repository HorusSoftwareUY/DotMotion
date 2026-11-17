global using Microsoft.Maui;
global using Microsoft.Maui.Controls;
global using Microsoft.Maui.Graphics;
using DotMotion;

int passed = 0;
void Check(bool condition, string description)
{
    if (!condition) throw new InvalidOperationException(description);
    passed++; Console.WriteLine($"PASS {description}");
}
var content = new SizedPresenter();
var overlay = new OldNativeSurface();
var layout = new ContentOverlayLayout(content);
layout.Add(content); layout.Add(overlay);
Microsoft.Maui.ILayout view = layout;

foreach (var size in new[] { new Size(300,182), new Size(268,170), new Size(244,92), new Size(276,108), new Size(300,182) })
{
    content.Resize(size);
    var measured = view.CrossPlatformMeasure(400, double.PositiveInfinity);
    Check(measured == size, $"content controls size {size}");
    Check(overlay.MeasuredDuringProbe == 0, "old native surface does not hold layout open");
    view.CrossPlatformArrange(new Rect(0,0,size.Width,size.Height));
    Check(overlay.LastBounds.Size == size, "surface follows current arranged size");
    overlay.MeasuredDuringProbe = 0;
}
content.Resize(new Size(300,182));
var constrained = view.CrossPlatformMeasure(220,150);
Check(constrained == new Size(220,150), "parent constraints still apply");
content.IsVisible = false;
Check(view.CrossPlatformMeasure(400,400) == Size.Zero, "collapsed content contributes no size");
Console.WriteLine($"{passed} layout regression checks passed.");

sealed class SizedPresenter : ContentPresenter
{
    Size _size;
    public void Resize(Size size) { _size=size; InvalidateMeasure(); }
    protected override Size MeasureOverride(double widthConstraint, double heightConstraint) =>
        new(Math.Min(widthConstraint,_size.Width), Math.Min(heightConstraint,_size.Height));
}
sealed class OldNativeSurface : View
{
    public int MeasuredDuringProbe;
    public Rect LastBounds;
    protected override Size MeasureOverride(double widthConstraint, double heightConstraint)
    { MeasuredDuringProbe++; return new Size(800,600); }
    protected override Size ArrangeOverride(Rect bounds) { LastBounds=bounds; return bounds.Size; }
}
