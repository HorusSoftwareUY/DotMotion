namespace DotMotion;

// Reads native MAUI state; never changes consumer bindings, text, selection or commands.
internal static class InputFeedback
{
    public static bool Supports(View? view) => view is Entry or Editor or SearchBar or Picker or DatePicker or TimePicker;
    public static bool IsEditing(View? view) => view is { IsEnabled: true, IsVisible: true } && view switch
    {
        Picker p => p.IsOpen,
        DatePicker p => p.IsOpen,
        TimePicker p => p.IsOpen,
        Entry or Editor or SearchBar => view.IsFocused,
        _ => false,
    };
    public static void Close(View view)
    {
        switch (view)
        {
            case Picker p: p.IsOpen = false; break;
            case DatePicker p: p.IsOpen = false; break;
            case TimePicker p: p.IsOpen = false; break;
        }
        if (view.IsFocused) view.Unfocus();
    }
}
