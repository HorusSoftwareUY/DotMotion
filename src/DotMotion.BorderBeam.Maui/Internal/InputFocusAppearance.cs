namespace DotMotion;

// Creates a temporary appearance instead of overwriting the application's properties/bindings.
internal static class InputFocusAppearance
{
    public static LightAppearance Resolve(LightAppearance rest, bool focused, bool active, double minimumWidth = 1.5)
    {
        if (!focused) return rest;
        return rest with
        {
            LineEnabled = true, LineWidth = Math.Max(minimumWidth, rest.LineWidth), LineOpacity = 1, LengthRatio = 1,
            PulseAmount = 0,
            // With decorative light off, retain a static focus outline without halos.
            InnerGlowEnabled = active && rest.InnerGlowEnabled,
            OuterGlowEnabled = active && rest.OuterGlowEnabled,
        };
    }
}
