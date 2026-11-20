using System.Collections.ObjectModel;
using System.Diagnostics.CodeAnalysis;
using Microsoft.UI.Xaml;
using Windows.UI;

namespace DotMotion.Effects;

public static partial class BorderBeam
{
    public static readonly DependencyProperty PaletteProperty =
        AppearanceOption<BorderBeamPalette>("Palette", BorderBeamPalette.Spectrum);
    public static readonly DependencyProperty ColorsProperty =
        AppearanceOption<ObservableCollection<Color>?>("Colors", null);
    public static readonly DependencyProperty LineEnabledProperty =
        AppearanceOption<bool>("LineEnabled", true);
    public static readonly DependencyProperty InnerGlowEnabledProperty =
        AppearanceOption<bool>("InnerGlowEnabled", true);
    public static readonly DependencyProperty OuterGlowEnabledProperty =
        AppearanceOption<bool>("OuterGlowEnabled", true);
    public static readonly DependencyProperty LineWidthProperty =
        AppearanceOption<double>("LineWidth", LightDefaults.LineWidth);
    public static readonly DependencyProperty LineOpacityProperty =
        AppearanceOption<double>("LineOpacity", LightDefaults.LineOpacity);
    public static readonly DependencyProperty LengthRatioProperty =
        AppearanceOption<double>("LengthRatio", LightDefaults.LengthRatio);
    public static readonly DependencyProperty DurationProperty =
        AppearanceOption<double>("Duration", LightDefaults.Duration);
    public static readonly DependencyProperty InnerGlowSizeProperty =
        AppearanceOption<double>("InnerGlowSize", LightDefaults.InnerGlowSize);
    public static readonly DependencyProperty InnerGlowOpacityProperty =
        AppearanceOption<double>("InnerGlowOpacity", LightDefaults.InnerGlowOpacity);
    public static readonly DependencyProperty OuterGlowSizeProperty =
        AppearanceOption<double>("OuterGlowSize", LightDefaults.OuterGlowSize);
    public static readonly DependencyProperty OuterGlowOpacityProperty =
        AppearanceOption<double>("OuterGlowOpacity", LightDefaults.OuterGlowOpacity);
    public static readonly DependencyProperty PulseAmountProperty =
        AppearanceOption<double>("PulseAmount", LightDefaults.PulseAmount);
    public static readonly DependencyProperty PulseDurationProperty =
        AppearanceOption<double>("PulseDuration", LightDefaults.PulseDuration);
    public static readonly DependencyProperty GlowPaddingProperty =
        AppearanceOption<double>("GlowPadding", LightDefaults.GlowPadding);
    public static readonly DependencyProperty FocusFeedbackEnabledProperty =
        AppearanceOption<bool>("FocusFeedbackEnabled", true);
    public static readonly DependencyProperty FocusLineWidthProperty =
        AppearanceOption<double>("FocusLineWidth", 1.5);
    public static readonly DependencyProperty PressFeedbackEnabledProperty =
        AppearanceOption<bool>("PressFeedbackEnabled", true);

    public static BorderBeamPalette GetPalette(DependencyObject target) =>
        (BorderBeamPalette)target.GetValue(PaletteProperty);
    public static void SetPalette(DependencyObject target, BorderBeamPalette value) =>
        target.SetValue(PaletteProperty, value);

    public static ObservableCollection<Color>? GetColors(DependencyObject target) =>
        (ObservableCollection<Color>?)target.GetValue(ColorsProperty);
    public static void SetColors(DependencyObject target, ObservableCollection<Color>? value) =>
        target.SetValue(ColorsProperty, value);

    public static bool GetLineEnabled(DependencyObject target) =>
        (bool)target.GetValue(LineEnabledProperty);
    public static void SetLineEnabled(DependencyObject target, bool value) =>
        target.SetValue(LineEnabledProperty, value);

    public static bool GetInnerGlowEnabled(DependencyObject target) =>
        (bool)target.GetValue(InnerGlowEnabledProperty);
    public static void SetInnerGlowEnabled(DependencyObject target, bool value) =>
        target.SetValue(InnerGlowEnabledProperty, value);

    public static bool GetOuterGlowEnabled(DependencyObject target) =>
        (bool)target.GetValue(OuterGlowEnabledProperty);
    public static void SetOuterGlowEnabled(DependencyObject target, bool value) =>
        target.SetValue(OuterGlowEnabledProperty, value);

    public static double GetLineWidth(DependencyObject target) =>
        ReadNumber(target, LineWidthProperty, 0, 24, LightDefaults.LineWidth);
    public static void SetLineWidth(DependencyObject target, double value) =>
        SetNumber(target, LineWidthProperty, value, 0, 24);

    public static double GetLineOpacity(DependencyObject target) =>
        ReadNumber(target, LineOpacityProperty, 0, 1, LightDefaults.LineOpacity);
    public static void SetLineOpacity(DependencyObject target, double value) =>
        SetNumber(target, LineOpacityProperty, value, 0, 1);

    public static double GetLengthRatio(DependencyObject target) =>
        ReadNumber(target, LengthRatioProperty, 0, 1, LightDefaults.LengthRatio);
    public static void SetLengthRatio(DependencyObject target, double value) =>
        SetNumber(target, LengthRatioProperty, value, 0, 1);

    public static double GetDuration(DependencyObject target) =>
        ReadNumber(target, DurationProperty, .1, 120, LightDefaults.Duration);
    public static void SetDuration(DependencyObject target, double value) =>
        SetNumber(target, DurationProperty, value, .1, 120);

    public static double GetInnerGlowSize(DependencyObject target) =>
        ReadNumber(target, InnerGlowSizeProperty, 0, 512, LightDefaults.InnerGlowSize);
    public static void SetInnerGlowSize(DependencyObject target, double value) =>
        SetNumber(target, InnerGlowSizeProperty, value, 0, 512);

    public static double GetInnerGlowOpacity(DependencyObject target) =>
        ReadNumber(target, InnerGlowOpacityProperty, 0, 1, LightDefaults.InnerGlowOpacity);
    public static void SetInnerGlowOpacity(DependencyObject target, double value) =>
        SetNumber(target, InnerGlowOpacityProperty, value, 0, 1);

    public static double GetOuterGlowSize(DependencyObject target) =>
        ReadNumber(target, OuterGlowSizeProperty, 0, 128, LightDefaults.OuterGlowSize);
    public static void SetOuterGlowSize(DependencyObject target, double value) =>
        SetNumber(target, OuterGlowSizeProperty, value, 0, 128);

    public static double GetOuterGlowOpacity(DependencyObject target) =>
        ReadNumber(target, OuterGlowOpacityProperty, 0, 1, LightDefaults.OuterGlowOpacity);
    public static void SetOuterGlowOpacity(DependencyObject target, double value) =>
        SetNumber(target, OuterGlowOpacityProperty, value, 0, 1);

    public static double GetPulseAmount(DependencyObject target) =>
        ReadNumber(target, PulseAmountProperty, 0, 1, LightDefaults.PulseAmount);
    public static void SetPulseAmount(DependencyObject target, double value) =>
        SetNumber(target, PulseAmountProperty, value, 0, 1);

    public static double GetPulseDuration(DependencyObject target) =>
        ReadNumber(target, PulseDurationProperty, .1, 120, LightDefaults.PulseDuration);
    public static void SetPulseDuration(DependencyObject target, double value) =>
        SetNumber(target, PulseDurationProperty, value, .1, 120);

    public static double GetGlowPadding(DependencyObject target) =>
        ReadNumber(target, GlowPaddingProperty, 0, 256, LightDefaults.GlowPadding);
    public static void SetGlowPadding(DependencyObject target, double value) =>
        SetNumber(target, GlowPaddingProperty, value, 0, 256);

    public static bool GetFocusFeedbackEnabled(DependencyObject target) =>
        (bool)target.GetValue(FocusFeedbackEnabledProperty);
    public static void SetFocusFeedbackEnabled(DependencyObject target, bool value) =>
        target.SetValue(FocusFeedbackEnabledProperty, value);

    public static double GetFocusLineWidth(DependencyObject target) =>
        ReadNumber(target, FocusLineWidthProperty, 0, 24, 1.5);
    public static void SetFocusLineWidth(DependencyObject target, double value) =>
        SetNumber(target, FocusLineWidthProperty, value, 0, 24);

    public static bool GetPressFeedbackEnabled(DependencyObject target) =>
        (bool)target.GetValue(PressFeedbackEnabledProperty);
    public static void SetPressFeedbackEnabled(DependencyObject target, bool value) =>
        target.SetValue(PressFeedbackEnabledProperty, value);

    static DependencyProperty AppearanceOption<
        [DynamicallyAccessedMembers(DynamicallyAccessedMemberTypes.PublicConstructors |
            DynamicallyAccessedMemberTypes.NonPublicConstructors |
            DynamicallyAccessedMemberTypes.PublicFields |
            DynamicallyAccessedMemberTypes.PublicProperties)] T>(string name, T initial) =>
        DependencyProperty.RegisterAttached(name, typeof(T), typeof(BorderBeam), new PropertyMetadata(initial, AppearanceChanged));

    static bool InRange(double value, double min, double max) => double.IsFinite(value) && value >= min && value <= max;

    static double ReadNumber(DependencyObject target, DependencyProperty property, double min, double max, double fallback)
    {
        // Bindings can write dependency properties directly, bypassing the setter.
        var value = (double)target.GetValue(property);
        return InRange(value, min, max) ? value : fallback;
    }

    static void SetNumber(DependencyObject target, DependencyProperty property, double value, double min, double max)
    {
        if (!InRange(value, min, max))
            throw new ArgumentOutOfRangeException(nameof(value));
        target.SetValue(property, value);
    }

    static void AppearanceChanged(DependencyObject sender, DependencyPropertyChangedEventArgs args)
    {
        if (sender is FrameworkElement target && Attachments.TryGetValue(target, out var attachment))
            attachment.RefreshAppearance();
    }
}
