namespace DotMotion;

/// <summary>
/// An opt-in native Entry with its platform frame removed. BorderBeam or an outer Border supplies the outline.
/// Keeps the native keyboard, cursor, text selection, bindings and accessibility.
/// </summary>
public sealed class BorderlessEntry : Entry
{
    /// <inheritdoc />
    protected override void OnHandlerChanged()
    {
        base.OnHandlerChanged();
#if IOS
        if (Handler?.PlatformView is UIKit.UITextField field)
        {
            field.BorderStyle = UIKit.UITextBorderStyle.None;
            field.BackgroundColor = UIKit.UIColor.Clear;
            field.Layer.BorderWidth = 0;
            field.Layer.CornerRadius = 0;
            if (field.LeftView is null) { field.LeftView = new UIKit.UIView(new CoreGraphics.CGRect(0, 0, 12, 1)); field.LeftViewMode = UIKit.UITextFieldViewMode.Always; }
            if (field.RightView is null) { field.RightView = new UIKit.UIView(new CoreGraphics.CGRect(0, 0, 12, 1)); field.RightViewMode = UIKit.UITextFieldViewMode.Always; }
        }
#elif ANDROID
        if (Handler?.PlatformView is Android.Widget.EditText field)
        {
            int left = field.PaddingLeft, top = field.PaddingTop, right = field.PaddingRight, bottom = field.PaddingBottom;
            field.Background = null;
            int inset = (int)Math.Ceiling(12 * (field.Resources?.DisplayMetrics?.Density ?? 1));
            field.SetPadding(Math.Max(left, inset), top, Math.Max(right, inset), bottom);
        }
#endif
    }
}
