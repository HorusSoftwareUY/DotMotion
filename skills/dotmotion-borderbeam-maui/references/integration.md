# Integration reference

## Dependency preflight

1. Inspect the app project, imported properties, `Directory.Packages.props` if present, and any lock file for the intended iOS or Android target. Check the effective `MauiVersion`, direct references and resolved transitive dependencies. From the app directory, examples for Android are:

   ```sh
   dotnet msbuild App.csproj -p:TargetFramework=net10.0-android -getProperty:MauiVersion -getItem:PackageReference,PackageVersion
   dotnet package list --project App.csproj --framework net10.0-android --include-transitive --no-restore
   ```

   The second command requires existing restore assets. If missing or stale, restore the unmodified app for the target first or report that the transitive graph is unverified. Use the app's actual target framework and preserve its target list.

2. The current packages require `Microsoft.Maui.Controls >= 10.0.80` and `SkiaSharp >= 4.148.0` through Core, including with DrawnUI. The direct SkiaSharp connector also requires `SkiaSharp.Views.Maui.Controls >= 4.148.0`. If an existing lower direct version wins, restore can fail with `NU1605`. For a project using `Version="$(MauiVersion)"` that evaluates to 10.0.20, setting `<MauiVersion>10.0.80</MauiVersion>` in the owning app configuration resolves that downgrade. For centrally managed versions, use the owning configuration rather than adding a competing version in the app. Preserve a compatible higher version.
3. If the app uses SkiaSharp 3.x, flag the major-version migration before adding DotMotion. Check whether any other package caps SkiaSharp below 4.148.0. For app code using `SKPaint.TextSize`, `FakeBoldText` or `TextAlign`, the tested migration uses `SKFont` for size and emboldening and passes alignment to `SKCanvas.DrawText`. Build the app after resolving the dependency versions and again after any source migration. Preserve any existing dependency constraints until the developer chooses how to resolve the conflict. [NuGet NU1605](https://learn.microsoft.com/en-us/nuget/reference/errors-and-warnings/nu1605).

## Feed and setup

Install BorderBeam and one connector at the same version. For a private candidate, configure the supplied local feed alongside NuGet.org and keep the matching Core archive in the feed for transitive restore. For a published release, use the verified NuGet.org version. The mobile packages support iOS 15+ and Android API 23+.

```csharp
using DotMotion;
builder.UseMauiApp<App>().UseDotMotionSkiaSharp();
// Alternative in the app that selected DrawnUI:
// builder.UseMauiApp<App>().UseDotMotionDrawnUI();
```

For existing UseDrawnUi setup, preserve it and pass initializeDrawnUI: false. Installing a connector without registering it produces an actionable error when the effect loads; registering two different DotMotion engines fails explicitly.

## Attached properties: existing controls

```xml
xmlns:dotmotion="clr-namespace:DotMotion.Effects;assembly=DotMotion.BorderBeam.Maui"

<VerticalStackLayout Padding="24" Spacing="24">
    <Button Text="Continue" Command="{Binding ContinueCommand}"
            dotmotion:BorderBeam.IsEnabled="True"
            dotmotion:BorderBeam.IsActive="{Binding IsWorking}" />
    <Entry Text="{Binding Message}" Placeholder="Message"
           dotmotion:BorderBeam.IsEnabled="True" />
</VerticalStackLayout>
```

The original control keeps its parent, native interaction and bindings. The decoration uses a native-only layer in an existing compatible host (Grid, stacks, FlexLayout, AbsoluteLayout, ContentView or Border), not a managed child that changes stack spacing. A parent may contain decorated and plain controls together. Direct Page content without a compatible host, custom handlers, unequal radii and complex transforms need separate consideration; do not promise universal support.

Native IsEnabled disables a control; attached BorderBeam.IsEnabled installs/removes light and is independent. IsActive fades light, and IsAnimating freezes motion. An Entry with focus feedback can retain a static full outline while decorative Active is off.

Attached states:

- Button: PressFeedbackEnabled defaults true and brightens inner glow, if enabled; no injected command or scaling.
- Entry, Editor and SearchBar (focus), Picker/DatePicker/TimePicker (IsOpen): FocusFeedbackEnabled defaults true; full, stationary outline with width max(LineWidth, FocusLineWidth). FocusLineWidth defaults 1.5 dp. No breathing while focused. Removing the effect restores an explicitly removed native frame.
- Card: preserve its own gestures; attached properties do not supply a press/action preset. Selected is app-owned, distinct from input focus and text selection.

Do not replace existing styles with wrapper interaction presets when the developer selected attached properties. The app may disable the two feedback flags and control appearance through bindings, styles or VisualStateManager.

## Appearance

Defaults: Spectrum palette, 1 dp line at LineOpacity .55, LengthRatio .47, Duration 2.6 seconds, inner size/opacity 16/.55, outer 4/.16, PulseAmount 0, PulseDuration 4.8 seconds and GlowPadding 8 dp. LineOpacity affects the resting line independently of the glows. The focus outline uses full line opacity with the selected colors. Attached radius -1 infers a uniform full-bounds RoundRectangleGeometry Clip, Border, Button, ImageButton or BoxView, with fallback 16 dp; wrapper fallback is 24 dp.

Colors is an instance-owned ObservableCollection of MAUI Color values; nonempty overrides Palette, clearing restores Palette. Edit UI collections on the UI thread. LengthRatio is 0–1, including a full seamless perimeter at 1. Layer flags are independent. GlowPadding in the attached API extends drawing space without changing the consumer's padding; parent clipping can still limit the halo. The wrapper reserves that space in its own layout.

```xml
<Button Text="Inner gradient"
        dotmotion:BorderBeam.IsEnabled="True"
        dotmotion:BorderBeam.LineEnabled="False"
        dotmotion:BorderBeam.OuterGlowEnabled="False"
        dotmotion:BorderBeam.LengthRatio="1">
    <dotmotion:BorderBeam.Colors>
        <Color>#31C6ED</Color><Color>#BC72F7</Color><Color>#F18CBE</Color>
    </dotmotion:BorderBeam.Colors>
</Button>
```

## Wrapper: optional presets

Use another alias if attached properties are also present:

```xml
xmlns:motion="clr-namespace:DotMotion;assembly=DotMotion.BorderBeam.Maui"

<motion:BorderBeam Palette="Ocean" Interaction="Button">
    <Button Text="Continue" Command="{Binding ContinueCommand}" />
</motion:BorderBeam>
```

Use the explicit CLR/assembly namespace shown above for a standalone wrapper example. The optional urn:dotmotion schema requires a C# reference to the effect assembly; XamlC cannot discover it solely through connector registration.

Default Interaction=None only adds light. Button observes native Pressed/Released; its command stays native. The preset scales to 97% and attenuates content to 78% of original values; reduced motion omits scale. Card requires a wrapper Command for activation and cancels on dragging/scrolling. Preserve app actions rather than inventing one for an informational card.

Input observes the first supported input: full stationary outline of at least 1.5 dp, without travel or breathing. Text inputs use focus; selectors use IsOpen. Closing restores the current consumer appearance without replacing bindings. With IsActive=False, focus retains a static outline without halos.

```xml
<motion:BorderBeam Interaction="Input" CornerRadius="20" InputHorizontalPadding="12" RemoveNativeBorder="True">
    <Editor Placeholder="Message" Text="{Binding Message}" />
</motion:BorderBeam>
```

BorderlessEntry remains an optional legacy Entry helper; an ordinary supported input can use wrapper RemoveNativeBorder and InputHorizontalPadding. Attached integration can keep an ordinary Entry with RemoveNativeBorder instead. Neither changes all inputs globally or removes a separate Border stroke the app created. Done dismissal remains app-owned through Completed/Unfocus.

InputHorizontalPadding defaults -1: leave native spacing untouched. Values 0–256 request a **minimum** uniform horizontal inset, preserving larger native spacing; 0 does not force zero padding. RemoveNativeBorder defaults false and affects only this instance. Existing explicit Entry removal keeps its 12 dp convenience default. These options are reversible on detach; later application edits to the owned native properties are preserved. No global handler mappings are installed. A separate Border stroke remains app-owned.

The effect follows an existing uniform clip but does not create it: setting CornerRadius changes light only. For rounded content, keep the app's native shape/Clip in sync. No unequal corner radii or glyph/image-alpha outlines. Direct effects on Switch, CheckBox, RadioButton, Slider, Stepper, ProgressBar and ActivityIndicator are outside the supported design; they may remain inside a decorated group. WebView, maps, camera and media players are outside scope.

## Verification boundaries

Build the real target app and verify its package graph. The supplied current-consumer verifier checks an external copy with local NuGets; its compile-only and full-build modes are reported separately, and neither is physical runtime validation. Keep unsupported targets explicit. Native scroll/recycling, long sessions, screen readers and keyboard behavior require the validation appropriate to the actual scenario. Do not transfer historical CPU/memory results or describe drawing callback counts as FPS.

The repository now pins SDK/workload 10.0.301/10.0.301.1 for its tested Xcode 26.5 profile. Do not impose that pin on an unrelated existing app: inspect its own toolchain compatibility. Use the validation record for the exact package version and configuration. Keep source compilation, physical validation and full trimming or NativeAOT claims separate.

## Known radius limitation

Explicit effect CornerRadius wins; otherwise the adapter reads a supported uniform clip/control radius. If a native Button leaves CornerRadius at the platform-default sentinel, attached light currently falls back to 16 dp and may not match the theme's actual shape. Automatic platform-radius detection is deferred. Explain this if observed; do not silently replace the consumer's style, assign an arbitrary radius or claim it is fixed. An explicit uniform control radius can be agreed as a workaround. For drawn-node geometry and its separate integration, read drawn-controls.md.
