# DotMotion BorderBeam for .NET MAUI

Wrap existing MAUI content with `DotMotion.BorderBeam`, or add attached properties to existing controls. Both approaches use the renderer selected in MauiProgram. Requires .NET 10 MAUI on iOS or Android, `Microsoft.Maui.Controls` 10.0.80 or newer, and `SkiaSharp` 4.148.0 or newer.

Install this package and one rendering connector:

- `HorusStudio.DotMotion.Maui.SkiaSharp` and `builder.UseDotMotionSkiaSharp()`
- `HorusStudio.DotMotion.Maui.DrawnUI` and `builder.UseDotMotionDrawnUI()`

Use the same DotMotion version for both packages. Import `DotMotion` in `MauiProgram.cs` and register the connector before `builder.Build()`.

```xml
xmlns:dotmotion="clr-namespace:DotMotion.Effects;assembly=DotMotion.BorderBeam.Maui"

<Button Text="Continue" dotmotion:BorderBeam.IsEnabled="True" />
```

Custom Colors, Palette, LineEnabled, InnerGlowEnabled, OuterGlowEnabled, LineWidth, LineOpacity, LengthRatio (0–1), Duration, glow sizes/opacities and breathing settings support XAML and bindings. For an input with a single focus outline, opt in to `dotmotion:BorderBeam.RemoveNativeBorder="True"`; native editing and commands stay on the existing control. Focus feedback uses a minimum 1.5 dp full outline. Disable FocusFeedbackEnabled or PressFeedbackEnabled to manage those appearances yourself. Persistent selection remains app-owned.

The automatic decoration uses an existing supported native host without adding managed layout children. Parent clipping can still limit an outer halo; the library never changes consumer padding or margins silently. The wrapper API and its optional interaction presets remain available with a separate `DotMotion` namespace alias.

## Native inputs

Entry, Editor and SearchBar use native editing focus; Picker, DatePicker and TimePicker use their native IsOpen state. FocusFeedbackEnabled defaults to true. The effective full outline is at least FocusLineWidth (default 1.5 dp) and stops motion, without changing the consumer's values or bindings. Closing restores the current bound style. IsActive=false retains only the static focus line, without halos.

InputHorizontalPadding is an explicit uniform minimum horizontal inset in dp, default -1 (native). RemoveNativeBorder is an independent explicit, reversible input-frame option; borderless Entry keeps a 12 dp minimum inset on both platforms. The Editor iOS placeholder and entered text share the same inset. SearchBar frame removal preserves native text, icon, keyboard and actions. Neither option changes managed layout padding or margins. Input presets on the wrapper expose the same appearance options and observe the first supported input.

CornerRadius=-1 infers a full-view uniform RoundRectangleGeometry clip or native Border/Button/ImageButton/BoxView radius. An explicit effect radius wins. DotMotion does not create the consumer's clip. Arbitrary shapes and asymmetric corners are outside scope.

Direct effects on Switch, CheckBox, RadioButton, Slider, Stepper, ProgressBar and ActivityIndicator are outside product support; they may remain native children of a decorated group.


## DrawnUI controls

BorderBeam attached properties support rectangular `SkiaShape` cards, `SkiaButton` and `SkiaEditor` (single or multiline), plus `SkiaImage`, `SkiaLayout`, `ContentLayout`, `SkiaGrid`, `SkiaStack`, `SkiaRow`, `SkiaWrap`, `SkiaLayer`, `SkiaScroll`, `SkiaCarousel` and `SkiaWheelPicker` in an existing Canvas.

For images and layouts, the effect follows the view bounds. Set `BorderBeam.CornerRadius` to match a uniform clip already set by the app. The effect follows the viewport of a scroll or carousel. The wheel uses a static full outline while scrolling, and resumes its normal effect after stopping. `RemoveNativeBorder` and `InputHorizontalPadding` apply only to native MAUI inputs.

```xml
<!-- xmlns:dotmotion="clr-namespace:DotMotion.Effects;assembly=DotMotion.BorderBeam.Maui" -->
<draw:SkiaButton Text="Continue" CommandTapped="{Binding ContinueCommand}"
    dotmotion:BorderBeam.IsEnabled="True"
    dotmotion:BorderBeam.Palette="Ocean" />
```

The effect references only Core; the selected connector supplies drawn-node access. SkiaSharp-only installations do not acquire a DrawnUI dependency. Detection of the default native-platform button radius remains pending; explicitly configured uniform radii retain their existing behavior.

## Spectrum identity

Spectrum uses the six approved DotMotion colors in 1.0.1: #47D4ED, #4E8AE1, #9E72F4, #E468B0, #F48783, #E9BC76. Leave Colors empty for the preset; nonempty custom Colors retain priority. The 1.0.0 gradient is unchanged in already published packages.

For animated drawn controls on an app-owned DrawnUI Canvas, request `RenderingMode="Accelerated"` when appropriate; the tested DrawnUI Default mode uses software rendering. Registration does not change an existing scene's rendering mode. DotMotion's own surfaces over native MAUI controls already request acceleration; they do not require adding a Canvas.
