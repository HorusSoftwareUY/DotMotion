using Microsoft.Maui.Layouts;

namespace DotMotion;

// La decoración nunca decide el tamaño del control. Una vista nativa de dibujo
// puede devolver su tamaño anterior al medirse: incluirla en un Grid impedía
// reducir el alto del contenido, dejando la luz separada al pasar a Compact.
internal sealed class ContentOverlayLayout(ContentPresenter content) : Layout
{
    protected override ILayoutManager CreateLayoutManager() => new ContentOverlayManager(this, content);

    sealed class ContentOverlayManager(ContentOverlayLayout layout, IView content) : LayoutManager(layout)
    {
        public override Size Measure(double widthConstraint, double heightConstraint)
        {
            var desired = content.Visibility == Visibility.Collapsed
                ? Size.Zero : content.Measure(widthConstraint, heightConstraint);
            Microsoft.Maui.ILayout owner = layout;
            return new Size(
                ResolveConstraints(widthConstraint, owner.Width, desired.Width, owner.MinimumWidth, owner.MaximumWidth),
                ResolveConstraints(heightConstraint, owner.Height, desired.Height, owner.MinimumHeight, owner.MaximumHeight));
        }

        public override Size ArrangeChildren(Rect bounds)
        {
            foreach (var child in layout)
            {
                if (child.Visibility == Visibility.Collapsed) continue;
                // La superficie recibe los límites actuales, también al achicarse.
                // El ContentPresenter conserva su Margin para reservar GlowPadding.
                child.Measure(bounds.Width, bounds.Height);
                child.Arrange(bounds);
            }
            return bounds.Size;
        }
    }
}
