# Uno integration reference

## Package and installation

Reference baseline: `HorusStudio.DotMotion.BorderBeam.Uno` **0.1.0-preview.8**, .NET 10, Uno.Sdk 6.7.45, Uno.WinUI 6.7.359 and SkiaSharp 3.119.2. Verify against the requested package when using another version. iOS and Android with Uno's Skia renderer are in scope.

In the app project (or put the version in `Directory.Packages.props` for central package management):

```xml
<ItemGroup>
    <PackageReference Include="HorusStudio.DotMotion.BorderBeam.Uno" Version="[0.1.0-preview.8]" />
</ItemGroup>
```

For private testing, add the supplied package directory as a local source in the app's NuGet.Config, keeping existing dependency sources and respecting package source mapping. Do not assume this preview is available on NuGet.org. No connector registration is required.

## Minimal integration

Keep the existing Page's `x:Class` and namespaces. Add `xmlns:dotmotion="using:DotMotion.Effects"`. On an existing supported control inside a suitable Grid, add only:

```xml
dotmotion:BorderBeam.IsEnabled="True"
```

A contextual example (the content and native styling belong to the app):

```xml
<Grid Padding="16">
    <Border x:Name="BeamTarget"
            CornerRadius="16"
            Background="#2D3643"
            Padding="16"
            dotmotion:BorderBeam.IsEnabled="True">
        <TextBlock Text="Recent activity" />
    </Border>
</Grid>
```

The example assumes `xmlns:x="http://schemas.microsoft.com/winfx/2006/xaml"` on the Page. Reuse an existing suitable Grid and preserve the consumer's styles instead of reproducing this design.

## Supported geometry and controls

The adapter accepts `Border`, `Panel` subclasses (including Grid, StackPanel, RelativePanel, Canvas and VariableSizedWrapGrid), `Button`, `TextBox`, `ComboBox`, `AutoSuggestBox`, `DatePicker`, `CalendarDatePicker`, `TimePicker`, `Image`, `Rectangle`, `ScrollViewer`, `ListViewBase` subclasses such as ListView/GridView, `FlipView`, `ItemsRepeater`, and an exact `ContentControl`. Do not infer support for arbitrary ContentControl subclasses from that exact-type check.

- Multiline input uses TextBox with the app's existing multiline configuration.
- Image button is a composition inside a supported Button.
- Put text inside a supported Border; the effect does not trace glyphs.
- Viewports and complete groups receive a rectangular outline, not an outline around every child.
- Switches, checkboxes, radio buttons, sliders, steppers and progress/loading indicators are outside direct supported integration. They may remain inside a decorated group.
- WebViews, maps, cameras, media players, arbitrary silhouettes and per-corner radii are outside scope.

The target needs a Grid ancestor **within the same scrolling region**. For a ScrollViewer's viewport, a Grid outside the viewport may host it; a child inside its scrolling content needs a Grid inside that content. Apply the same principle to lists and FlipView. For recycled rows, use a Grid in the DataTemplate, bind `IsEnabled`/`IsActive` to row data and check reused items, including undecorated ones.

`CornerRadius=-1` infers a uniform radius from Border/Control or a Rectangle with equal RadiusX/RadiusY. Otherwise it falls back to square corners. An explicit effect radius controls only the light. It neither rounds the image nor clips the app's content. Use an existing uniform clip/Border when needed and agreed to by the developer.

## Attached property defaults (24)

These are preview.8 defaults. Lengths use logical units; durations use seconds. `IsEnabled` is false until the app opts in.

| Property | Default | Meaning |
| --- | --- | --- |
| IsEnabled | false | Attach/remove the effect. |
| IsActive | true | App-owned visibility; editing feedback may still show the outline. |
| IsAnimating | true | Animate the visible effect; focus and reduced motion can pause it. |
| CornerRadius | -1 | Infer uniform corners; 0 is square. |
| Palette | Spectrum | Built-in gradient preset. |
| Colors | null/empty | Custom ObservableCollection of Windows.UI.Color; nonempty overrides Palette. |
| Duration | 2.6 | Seconds per lap. |
| LengthRatio | 0.47 | Lit fraction of perimeter, 0 to 1; 1 is full perimeter. |
| LineEnabled | true | Show contour line. |
| LineWidth | 1 | Contour width. |
| LineOpacity | 0.55 | Resting line opacity, 0 to 1. |
| InnerGlowEnabled | true | Show inward glow. |
| InnerGlowSize | 16 | Inward depth. |
| InnerGlowOpacity | 0.55 | Inward opacity, 0 to 1. |
| OuterGlowEnabled | true | Show outward glow. |
| OuterGlowSize | 4 | Outward depth. |
| OuterGlowOpacity | 0.16 | Outward opacity, 0 to 1. |
| PulseAmount | 0 | Breathing intensity, 0 to 1; 0 disables breathing. |
| PulseDuration | 4.8 | Seconds per breathing cycle. |
| GlowPadding | 8 | Extra drawing bounds; not layout padding. |
| FocusFeedbackEnabled | true | Enable editing emphasis. |
| FocusLineWidth | 1.5 | Minimum editing outline width. |
| PressFeedbackEnabled | true | Brighten supported pressed buttons. |
| IsEditing | false | App-managed editing/open state. |

Preset names: Spectrum, Aurora, Ocean, Sunset, Ember, Rose, Meadow, Pastel, Moonlight, Graphite. Marketing/demo colors are custom Colors, not a change to Spectrum.

## Custom colors

For a target named `BeamTarget`, call this **after InitializeComponent()**, on the UI thread. Use the existing target name in a consumer app.

```csharp
DotMotion.Effects.BorderBeam.SetColors(BeamTarget,
    new System.Collections.ObjectModel.ObservableCollection<Windows.UI.Color>
    {
        Windows.UI.Color.FromArgb(255, 71, 212, 237),
        Windows.UI.Color.FromArgb(255, 78, 138, 225),
        Windows.UI.Color.FromArgb(255, 158, 114, 244),
        Windows.UI.Color.FromArgb(255, 228, 104, 176),
        Windows.UI.Color.FromArgb(255, 244, 135, 131),
        Windows.UI.Color.FromArgb(255, 233, 188, 118),
    });
```

This is the custom Unlock Spectrum demo gradient. One or more colors are allowed; these six stops are an example. Bind Colors to a compatible observable collection if appropriate. Clearing it or calling `SetColors(BeamTarget, null)` restores Palette. Do not emit ellipses in generated color code.

## Appearance and app-owned state

For inner glow only, add these properties to the existing target:

```xml
dotmotion:BorderBeam.LineEnabled="False"
dotmotion:BorderBeam.OuterGlowEnabled="False"
dotmotion:BorderBeam.InnerGlowEnabled="True"
```

For a longer beam, use `LengthRatio="1"`; for breathing, set PulseAmount above zero. PulseAmount and PulseDuration control breathing of the glow, independently of Duration (rotation). Properties not requested keep their defaults.

A loading binding can use `dotmotion:BorderBeam.IsActive="{Binding IsLoading}"`. An app-managed picker can use `dotmotion:BorderBeam.IsEditing="{Binding IsPickerOpen}"`. Do not invent the app's binding source or replace existing events/commands.

## Optional single-outline TextBox

Only when requested, locally remove the field's own normal/focused border. Merge these resources with existing ones rather than replacing them:

```xml
<TextBox BorderThickness="0"
         dotmotion:BorderBeam.IsEnabled="True">
    <TextBox.Resources>
        <Thickness x:Key="TextControlBorderThemeThicknessFocused">0</Thickness>
    </TextBox.Resources>
</TextBox>
```

This changes native styling intentionally; BorderBeam alone does not do it. Configure input Padding with Uno styles if asked. There is no Uno RemoveNativeBorder or InputHorizontalPadding attached property.

## Troubleshooting and validation

- Missing light: check IsEnabled, active/editing state, nonzero bounds, visible layers/length, Grid host within the scroll region and Skia renderer.
- Clipped outer glow: inspect ancestor clipping and drawing room. Increasing GlowPadding does not reserve layout space.
- Radius mismatch: compare existing uniform native corners/clip with the effect radius. Explicitly exporting CornerRadius must not rewrite the native control's shape.
- Still light: check IsAnimating, focus/IsEditing and system motion preference before reporting a rendering failure.
- Double frame: native template border and effect are independent; use a local opt-in style change if the developer wants one outline.
- Keep package restore/build results separate from runtime, hardware and performance claims. Check actual pointer/editing/scroll behavior in the consuming app where possible.
