using Microsoft.Maui.Controls.Shapes;

namespace DotMotion;

// An existing content clip supplies shape, not a request for DotMotion to clip native controls.
internal static class UniformCornerRadius
{
    static double? Uniform(CornerRadius c) => c.TopLeft == c.TopRight && c.TopLeft == c.BottomLeft && c.TopLeft == c.BottomRight ? c.TopLeft : null;
    public static double Resolve(View? view, double fallback)
    {
        if (view is null) return fallback;
        if (view.Clip is RoundRectangleGeometry clip && Uniform(clip.CornerRadius) is double clipped
            && Math.Abs(clip.Rect.X) < .5 && Math.Abs(clip.Rect.Y) < .5
            && view.Width > 0 && view.Height > 0 && Math.Abs(clip.Rect.Width - view.Width) < .5 && Math.Abs(clip.Rect.Height - view.Height) < .5)
            return clipped;
        return view switch
        {
            Border { StrokeShape: RoundRectangle shape } => Uniform(shape.CornerRadius) ?? fallback,
            Button { CornerRadius: >= 0 } button => button.CornerRadius,
            ImageButton { CornerRadius: >= 0 } button => button.CornerRadius,
            BoxView box => Uniform(box.CornerRadius) ?? fallback,
            _ => fallback,
        };
    }
}
