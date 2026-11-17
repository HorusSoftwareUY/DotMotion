namespace DotMotion;

// Opt-in native appearance for this control only. All owned edits are restored on detach.
internal sealed class NativeInputAppearance(View target)
{
    object? _native;
    bool _remove;
    double _padding;
    readonly Edits _frame = new(), _inset = new();
    sealed class Edits
    {
        readonly List<Action> _restore = [];
        readonly List<IDisposable> _owned = [];
        public void Add(Action restore) => _restore.Add(restore);
        public void Keep(IDisposable owned) => _owned.Add(owned);
        public void Restore()
        {
            for (int i = _restore.Count - 1; i >= 0; i--) _restore[i]();
            _restore.Clear(); foreach (var owned in _owned) owned.Dispose(); _owned.Clear();
        }
#if IOS
        public void Own<T>(Foundation.NSObject owner, Func<T> get, Action<T> set, T value)
        {
            T original = get();
            if (EqualityComparer<T>.Default.Equals(original, value)) return;
            set(value);
            Add(() => { if (owner.Handle != IntPtr.Zero && EqualityComparer<T>.Default.Equals(get(), value)) set(original); });
        }
#endif
    }
    public void Apply(bool remove, double padding)
    {
        if (!InputFeedback.Supports(target) || (!remove && padding < 0) || target.Handler?.PlatformView is not { } native)
        { Restore(); return; }
        double effectivePadding = padding < 0 && remove && target is Entry ? 12 : padding;
        if (!ReferenceEquals(_native, native))
        {
            Restore(); _native = native; _remove = remove; _padding = effectivePadding;
            if (remove) ApplyFrame(native);
            if (effectivePadding >= 0) ApplyPadding(native, effectivePadding);
        }
        else if (_remove != remove)
        {
            _inset.Restore(); _frame.Restore(); _remove = remove; _padding = effectivePadding;
            if (remove) ApplyFrame(native);
            if (effectivePadding >= 0) ApplyPadding(native, effectivePadding);
        }
        else if (_padding != effectivePadding)
        {
            // An inset change must not reapply a frame edit over a newer application color/background.
            _inset.Restore(); _padding = effectivePadding;
            if (effectivePadding >= 0) ApplyPadding(native, effectivePadding);
        }
    }
    void ApplyFrame(object native)
    {
#if ANDROID
        if (native is Android.Widget.EditText field) RemoveAndroidBackground(field);
        else if (target is SearchBar && native is Android.Views.ViewGroup search)
        {
            RemoveAndroidBackground(search);
            foreach (var name in new[] { "search_plate", "submit_area" })
            {
                int id = search.Resources?.GetIdentifier(name, "id", search.Context?.PackageName) ?? 0;
                if (id != 0 && search.FindViewById(id) is { } plate) RemoveAndroidBackground(plate);
            }
            var input = AndroidDescendants(search).OfType<Android.Widget.EditText>().FirstOrDefault();
            if (input is not null) RemoveAndroidBackground(input);
        }
#elif IOS
        if (native is UIKit.UISearchBar search) RemoveSearchFrame(search);
        else if (native is UIKit.UITextField field)
        {
            _frame.Own(field, () => field.BorderStyle, v => field.BorderStyle = v, UIKit.UITextBorderStyle.None);
            _frame.Own(field, () => field.BackgroundColor, v => field.BackgroundColor = v, UIKit.UIColor.Clear);
            _frame.Own(field, () => field.Layer.BorderWidth, v => field.Layer.BorderWidth = v, (nfloat)0);
            _frame.Own(field, () => field.Layer.CornerRadius, v => field.Layer.CornerRadius = v, (nfloat)0);
        }
        else if (native is UIKit.UITextView editor)
        {
            _frame.Own(editor, () => editor.BackgroundColor, v => editor.BackgroundColor = v, UIKit.UIColor.Clear);
            _frame.Own(editor, () => editor.Layer.BorderWidth, v => editor.Layer.BorderWidth = v, (nfloat)0);
            _frame.Own(editor, () => editor.Layer.CornerRadius, v => editor.Layer.CornerRadius = v, (nfloat)0);
        }
#endif
    }
    void ApplyPadding(object native, double padding)
    {
#if ANDROID
        var field = native as Android.Widget.EditText ?? (native is Android.Views.ViewGroup search && target is SearchBar
            ? AndroidDescendants(search).OfType<Android.Widget.EditText>().FirstOrDefault() : null);
        if (field is not null) ApplyAndroidPadding(field, padding);
#elif IOS
        if (native is UIKit.UITextField field) ApplyTextFieldPadding(field, padding);
        else if (native is UIKit.UISearchBar search) ApplyTextFieldPadding(search.SearchTextField, padding);
        else if (native is UIKit.UITextView editor)
        {
            var inset = editor.TextContainerInset;
            var fragment = editor.TextContainer.LineFragmentPadding;
            var horizontal = (nfloat)Math.Max(padding, Math.Max((double)(inset.Left + fragment), (double)(inset.Right + fragment)));
            // Both MAUI's placeholder and UITextView text use the same horizontal fragment inset.
            _inset.Own(editor, () => editor.TextContainerInset, v => editor.TextContainerInset = v, new UIKit.UIEdgeInsets(inset.Top, 0, inset.Bottom, 0));
            _inset.Own(editor, () => editor.TextContainer.LineFragmentPadding, v => editor.TextContainer.LineFragmentPadding = v, horizontal);
            editor.SetNeedsLayout();
        }
#endif
    }
    public void Restore()
    {
        _inset.Restore(); _frame.Restore();
#if IOS
        if (_native is UIKit.UITextView editor && editor.Handle != IntPtr.Zero) editor.SetNeedsLayout();
#endif
        _native = null;
    }
#if ANDROID
    static IEnumerable<Android.Views.View> AndroidDescendants(Android.Views.ViewGroup group)
    {
        for (int i = 0; i < group.ChildCount; i++)
        {
            if (group.GetChildAt(i) is not { } child) continue;
            yield return child;
            if (child is Android.Views.ViewGroup nested)
                foreach (var descendant in AndroidDescendants(nested)) yield return descendant;
        }
    }
    static (int Left, int Top, int Right, int Bottom) Padding(Android.Views.View v) => (v.PaddingLeft, v.PaddingTop, v.PaddingRight, v.PaddingBottom);
    void RemoveAndroidBackground(Android.Views.View view)
    {
        var background = view.Background; var padding = Padding(view);
        if (background is null) return;
        view.Background = null; view.SetPadding(padding.Left, padding.Top, padding.Right, padding.Bottom);
        _frame.Add(() =>
        {
            if (view.Handle == IntPtr.Zero || view.Background is not null) return;
            var current = Padding(view);
            view.Background = background; view.SetPadding(current.Left, current.Top, current.Right, current.Bottom);
        });
    }
    void ApplyAndroidPadding(Android.Views.View view, double padding)
    {
        var original = Padding(view);
        int inset = (int)Math.Ceiling(padding * (view.Resources?.DisplayMetrics?.Density ?? 1));
        var desired = (Left: Math.Max(inset, original.Left), Top: original.Top, Right: Math.Max(inset, original.Right), Bottom: original.Bottom);
        if (original == desired) return;
        view.SetPadding(desired.Left, desired.Top, desired.Right, desired.Bottom);
        _inset.Add(() =>
        {
            if (view.Handle != IntPtr.Zero && Padding(view) == desired)
                view.SetPadding(original.Left, original.Top, original.Right, original.Bottom);
        });
    }
#elif IOS
    void ApplyTextFieldPadding(UIKit.UITextField field, double padding)
    {
        if (padding <= 0) return;
        if (field.LeftView is null)
        {
            var spacer = new UIKit.UIView(new CoreGraphics.CGRect(0, 0, padding, 1)); _inset.Keep(spacer);
            var mode = field.LeftViewMode;
            field.LeftViewMode = UIKit.UITextFieldViewMode.Always; field.LeftView = spacer;
            _inset.Add(() =>
            {
                // A later application accessory owns both the view and its display mode.
                if (field.Handle == IntPtr.Zero || !Equals(field.LeftView, spacer)) return;
                field.LeftView = null;
                if (field.LeftViewMode == UIKit.UITextFieldViewMode.Always) field.LeftViewMode = mode;
            });
        }
        if (field.RightView is null)
        {
            var spacer = new UIKit.UIView(new CoreGraphics.CGRect(0, 0, padding, 1)); _inset.Keep(spacer);
            var mode = field.RightViewMode;
            field.RightViewMode = UIKit.UITextFieldViewMode.Always; field.RightView = spacer;
            _inset.Add(() =>
            {
                if (field.Handle == IntPtr.Zero || !Equals(field.RightView, spacer)) return;
                field.RightView = null;
                if (field.RightViewMode == UIKit.UITextFieldViewMode.Always) field.RightViewMode = mode;
            });
        }
    }
    void RemoveSearchFrame(UIKit.UISearchBar search)
    {
        var field = search.SearchTextField;
        var style = search.SearchBarStyle; var background = search.BackgroundColor;
        var image = search.BackgroundImage;
        var fieldImage = search.GetSearchFieldBackgroundImage(UIKit.UIControlState.Normal);
        var fieldBackground = field.BackgroundColor; var border = field.BorderStyle; var width = field.Layer.BorderWidth;
        var clear = new UIKit.UIImage(); _frame.Keep(clear);
        search.SearchBarStyle = UIKit.UISearchBarStyle.Minimal;
        search.BackgroundColor = UIKit.UIColor.Clear; search.BackgroundImage = clear;
        search.SetSearchFieldBackgroundImage(clear, UIKit.UIControlState.Normal);
        field.BackgroundColor = UIKit.UIColor.Clear; field.BorderStyle = UIKit.UITextBorderStyle.None; field.Layer.BorderWidth = 0;
        _frame.Add(() =>
        {
            if (search.Handle == IntPtr.Zero) return;
            // Save later consumer changes before changing the bar style, which may reset native defaults.
            var nextBackground = Equals(search.BackgroundColor, UIKit.UIColor.Clear) ? background : search.BackgroundColor;
            var nextImage = Equals(search.BackgroundImage, clear) ? image : search.BackgroundImage;
            var currentFieldImage = search.GetSearchFieldBackgroundImage(UIKit.UIControlState.Normal);
            var nextFieldImage = Equals(currentFieldImage, clear) ? fieldImage : currentFieldImage;
            bool fieldAlive = field.Handle != IntPtr.Zero;
            var nextFieldBackground = !fieldAlive || Equals(field.BackgroundColor, UIKit.UIColor.Clear) ? fieldBackground : field.BackgroundColor;
            var nextBorder = !fieldAlive || field.BorderStyle == UIKit.UITextBorderStyle.None ? border : field.BorderStyle;
            var nextWidth = !fieldAlive || field.Layer.BorderWidth == 0 ? width : field.Layer.BorderWidth;
            if (search.SearchBarStyle == UIKit.UISearchBarStyle.Minimal) search.SearchBarStyle = style;
            search.BackgroundColor = nextBackground; search.BackgroundImage = nextImage;
            search.SetSearchFieldBackgroundImage(nextFieldImage, UIKit.UIControlState.Normal);
            if (field.Handle != IntPtr.Zero) { field.BackgroundColor = nextFieldBackground; field.BorderStyle = nextBorder; field.Layer.BorderWidth = nextWidth; }
        });
    }
#endif
}
