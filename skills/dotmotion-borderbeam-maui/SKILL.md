---
name: dotmotion-borderbeam-maui
description: Install, customize, or remove DotMotion BorderBeam on existing MAUI views or supported DrawnUI controls, choosing one connector. Use for BorderBeam integration, not general DrawnUI development or Uno.
---

# DotMotion BorderBeam for MAUI

Self-contained integration instructions for **MAUI + SkiaSharp** and **MAUI + DrawnUI**. No companion Markdown files are required. Use the real NuGet; do not reimplement the effect or copy renderer/lab sources into the consumer.

Public skill URL: https://skills.horus.com.uy/dotmotion-borderbeam-maui

## Choose the integration path

| Existing target | DotMotion connector | Registration |
| --- | --- | --- |
| Native MAUI controls with direct SkiaSharp rendering | HorusStudio.DotMotion.Maui.SkiaSharp | UseDotMotionSkiaSharp() |
| Native MAUI controls with DrawnUI rendering | HorusStudio.DotMotion.Maui.DrawnUI | UseDotMotionDrawnUI() |
| Supported drawn nodes in an existing DrawnUI Canvas | HorusStudio.DotMotion.Maui.DrawnUI | Preserve UseDrawnUi(); add UseDotMotionDrawnUI(initializeDrawnUI: false) |

Inspect the target project's frameworks, packages and MauiProgram. Honor the developer's chosen engine and integration format. Keep an existing registered DotMotion connector unless the developer requests a change. If the app has no selected connector and the developer has not chosen one, explain the existing setup and ask once which connector they want before installing it. An existing dependency is context, not an instruction to switch engines. Separate test apps may intentionally choose different engines.

Install `HorusStudio.DotMotion.BorderBeam.Maui` and exactly one shared connector: `HorusStudio.DotMotion.Maui.SkiaSharp` or `HorusStudio.DotMotion.Maui.DrawnUI`. Core arrives transitively. Both use Skia primitives; DrawnUI uses Skia internally, while selecting the direct connector must not introduce DrawnUI.

The public stable baseline is **1.0.0**, available on NuGet.org for all five DotMotion BorderBeam/Core/connector packages. Use 1.0.0 unless the developer requests another verified version. Install from NuGet.org; no private ZIP, local feed or renderer source is needed. Keep effect, Core and connector aligned. Preserve existing NuGet sources and package source mapping. Use the validation record for the exact version when reporting tested platforms.

The current packages target .NET 10 iOS and Android. Preserve other project TFMs; discuss conditional integration or unsupported targets rather than silently deleting them to make restore pass.

Prefer attached properties to decorate an existing target. Use the optional wrapper only when requested or when its interaction presets are intended. Preserve styles, dimensions, parents, commands, bindings and native interaction. Example colors and shapes are illustrative, not instructions to redesign the app.

## Dependency preflight

1. Inspect the app project, imported properties, `Directory.Packages.props` if present, and any lock file for the intended iOS or Android target. Check the effective `MauiVersion`, direct references and resolved transitive dependencies. From the app directory, examples for Android are:

   ```sh
   dotnet msbuild App.csproj -p:TargetFramework=net10.0-android -getProperty:MauiVersion -getItem:PackageReference,PackageVersion
   dotnet package list --project App.csproj --framework net10.0-android --include-transitive --no-restore
   ```

   The second command requires existing restore assets. If missing or stale, restore the unmodified app for the target first or report that the transitive graph is unverified. Use the app's actual target framework and preserve its target list.

2. The current packages require `Microsoft.Maui.Controls >= 10.0.80` and `SkiaSharp >= 4.148.0` through Core, including with DrawnUI. The direct SkiaSharp connector also requires `SkiaSharp.Views.Maui.Controls >= 4.148.0`. If an existing lower direct version wins, restore can fail with `NU1605`. For a project using `Version="$(MauiVersion)"` that evaluates to 10.0.20, setting `<MauiVersion>10.0.80</MauiVersion>` in the owning app configuration resolves that downgrade. For centrally managed versions, use the owning configuration rather than adding a competing version in the app. Preserve a compatible higher version.
3. If the app uses SkiaSharp 3.x, flag the major-version migration before adding DotMotion. Check whether any other package caps SkiaSharp below 4.148.0. For app code using `SKPaint.TextSize`, `FakeBoldText` or `TextAlign`, the tested migration uses `SKFont` for size and emboldening and passes alignment to `SKCanvas.DrawText`. Build the app after resolving the dependency versions and again after any source migration. Preserve any existing dependency constraints until the developer chooses how to resolve the conflict. [NuGet NU1605](https://learn.microsoft.com/en-us/nuget/reference/errors-and-warnings/nu1605).

## Packages and setup

Reference baseline: public stable **1.0.0** on NuGet.org. Install `HorusStudio.DotMotion.BorderBeam.Maui` and exactly one connector at the same version. `HorusStudio.DotMotion.Maui.Core` is restored transitively; do not require a separate installation. The mobile packages support iOS 15+ and Android API 23+.

Run these commands in the selected app project directory for the **SkiaSharp** path:

```sh
dotnet add package HorusStudio.DotMotion.BorderBeam.Maui --version 1.0.0
dotnet add package HorusStudio.DotMotion.Maui.SkiaSharp --version 1.0.0
```

For the **DrawnUI** path, use `HorusStudio.DotMotion.Maui.DrawnUI` instead of the SkiaSharp connector in the second command. For central package management, update the owning `Directory.Packages.props` instead of introducing competing version declarations. Do not replace the app's NuGet.Config or remove its sources. Ensure NuGet.org (`https://api.nuget.org/v3/index.json`) is enabled in the app's effective NuGet configuration. Do not force `--source` to NuGet.org: restore may also need private dependencies. If package source mapping routes `HorusStudio.DotMotion.*` to an old private/local feed, adjust only the conflicting DotMotion patterns so these public packages resolve from NuGet.org. Preserve unrelated sources, credentials and mappings; do not disable package source mapping globally.

```csharp
using DotMotion;
builder.UseMauiApp<App>().UseDotMotionSkiaSharp();
// Alternative in the app that selected DrawnUI:
// builder.UseMauiApp<App>().UseDotMotionDrawnUI();
```

For existing UseDrawnUi setup, preserve it and pass initializeDrawnUI: false. Installing a connector without registering it produces an actionable error when the effect loads; registering two different DotMotion engines fails explicitly.

Concrete public 1.0.0 references for the selected **SkiaSharp** path:

```xml
<ItemGroup>
    <PackageReference Include="HorusStudio.DotMotion.BorderBeam.Maui" Version="[1.0.0]" />
    <PackageReference Include="HorusStudio.DotMotion.Maui.SkiaSharp" Version="[1.0.0]" />
</ItemGroup>
```

For the **DrawnUI** path, replace only the connector reference with `HorusStudio.DotMotion.Maui.DrawnUI` at `[1.0.0]`. Do not install both connectors. Import `DotMotion` in MauiProgram.cs and register after the existing UseMauiApp call and before Build(). Preserve existing DrawnUI options and initialization.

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

Native MAUI targets covered by this integration include `Button`, `ImageButton`, `Entry`, `Editor`, `SearchBar`, `Picker`, `DatePicker`, `TimePicker`, `Border`, `ContentView`, `Grid`, `VerticalStackLayout`, `HorizontalStackLayout`, `StackLayout`, `FlexLayout`, `AbsoluteLayout`, `Image`, `BoxView`, `ScrollView`, `CollectionView` and `CarouselView`. Put a `Label` inside a decorated `Border`; the effect does not trace text glyphs. A viewport receives one outline, not a separate effect on every row. For recycled item effects, keep each target and its activation binding inside its existing DataTemplate and test decorated and plain reused rows.

The original control keeps its parent, native interaction and bindings. The decoration uses a native-only layer in an existing compatible host (Grid, stacks, FlexLayout, AbsoluteLayout, ContentView or Border), not a managed child that changes stack spacing. A parent may contain decorated and plain controls together. Direct Page content without a compatible host, custom handlers, unequal radii and complex transforms need separate consideration; do not promise universal support.

Native IsEnabled disables a control; attached BorderBeam.IsEnabled installs/removes light and is independent. IsActive fades light, and IsAnimating freezes motion. An Entry with focus feedback can retain a static full outline while decorative Active is off.

Attached states:

- Button: PressFeedbackEnabled defaults true and brightens inner glow, if enabled; no injected command or scaling.
- Entry, Editor and SearchBar (focus), Picker/DatePicker/TimePicker (IsOpen): FocusFeedbackEnabled defaults true; full, stationary outline with width max(LineWidth, FocusLineWidth). FocusLineWidth defaults 1.5 dp. No breathing while focused. Removing the effect restores an explicitly removed native frame.
- Card: preserve its own gestures; attached properties do not supply a press/action preset. Selected is app-owned, distinct from input focus and text selection.

Do not replace existing styles with wrapper interaction presets when the developer selected attached properties. The app may disable the two feedback flags and control appearance through bindings, styles or VisualStateManager.

## Appearance and attached property defaults (25)

Lengths use dp; durations use seconds. IsEnabled is false until opted in. These defaults apply to both MAUI connectors. The two native-input options do not restyle DrawnUI nodes.

| Property | Default | Meaning |
| --- | --- | --- |
| IsEnabled | false | Attach/remove the effect. |
| IsActive | true | App-owned visibility; editing feedback may still show the outline. |
| IsAnimating | true | Animate the visible effect; focus and reduced motion can pause it. |
| CornerRadius | -1 | Infer uniform corners; 0 is square. |
| Palette | Spectrum | Built-in gradient preset. |
| Colors | empty per-target collection | Custom ObservableCollection of MAUI Color; nonempty overrides Palette. |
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
| RemoveNativeBorder | false | Opt-in reversible frame removal on supported native MAUI inputs only. |
| InputHorizontalPadding | -1 | Preserve native spacing; 0–256 requests a minimum horizontal inset on supported native inputs only. |

Preset names: Spectrum, Aurora, Ocean, Sunset, Ember, Rose, Meadow, Pastel, Moonlight, Graphite (10 presets).

Version-specific Spectrum colors: published **1.0.0** retains the original stops `#E8391D`, `#FF4E73`, `#CA41D5`, `#7E4CF6`, `#5371FF`, `#33C7F1`. The source update for **1.0.1** changes Spectrum to the approved DotMotion identity stops `#47D4ED`, `#4E8AE1`, `#9E72F4`, `#E468B0`, `#F48783`, `#E9BC76`, previously called Unlock Spectrum in demos. That name is not an eleventh enum value. Verify 1.0.1 is published before recommending its installation; keep the public baseline above until then. To reproduce the identity with 1.0.0, explicitly set those six Colors. With 1.0.1 or later using this palette definition, leave Colors empty and use Palette=Spectrum. Nonempty custom Colors still override Palette.

The table above lists attached property defaults for version 1.0.0. LineOpacity affects the resting line independently of the glows. The focus outline uses full line opacity with the selected colors. Attached radius -1 infers a uniform full-bounds RoundRectangleGeometry Clip, Border, Button, ImageButton or BoxView, with fallback 16 dp; wrapper fallback is 24 dp.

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

Build the real target app and verify its package graph. Keep compile-only checks, full builds and physical runtime checks distinct; none implies that the others were performed. Keep unsupported targets explicit. Native scroll/recycling, long sessions, screen readers and keyboard behavior require the validation appropriate to the actual scenario. Do not transfer historical CPU/memory results or describe drawing callback counts as FPS.

The repository now pins SDK/workload 10.0.301/10.0.301.1 for its tested Xcode 26.5 profile. Do not impose that pin on an unrelated existing app: inspect its own toolchain compatibility. Use the validation record for the exact package version and configuration. Keep source compilation, physical validation and full trimming or NativeAOT claims separate.

## Known radius limitation

Explicit effect CornerRadius wins; otherwise the adapter reads a supported uniform clip/control radius. If a native Button leaves CornerRadius at the platform-default sentinel, attached light currently falls back to 16 dp and may not match the theme's actual shape. Automatic platform-radius detection is deferred. Explain this if observed; do not silently replace the consumer's style, assign an arbitrary radius or claim it is fixed. An explicit uniform control radius can be agreed as a workaround. For drawn-node geometry, use the DrawnUI controls section below.

## DrawnUI controls inside an existing Canvas

The supported target list for version 1.0.0 has 14 types: `SkiaShape`, `SkiaButton`, `SkiaEditor`, `SkiaImage`, `SkiaLayout`, `ContentLayout`, `SkiaGrid`, `SkiaStack`, `SkiaRow`, `SkiaWrap`, `SkiaLayer`, `SkiaScroll`, `SkiaCarousel`, `SkiaWheelPicker`.

### Supported targets and engine

Use `HorusStudio.DotMotion.BorderBeam.Maui` and `HorusStudio.DotMotion.Maui.DrawnUI` at the same version. Core is transitive.

| Package version | Direct DrawnUI targets |
| --- | --- |
| `0.1.0-preview.17` | Rectangular `SkiaShape` cards, `SkiaButton`, `SkiaEditor` (one or multiple lines) |
| `0.1.0-preview.18`–`0.1.0-preview.20` | The same targets plus `SkiaImage`, `SkiaLayout`, `ContentLayout`, `SkiaGrid`, `SkiaStack`, `SkiaRow`, `SkiaWrap`, `SkiaLayer`, `SkiaScroll`, `SkiaCarousel`, `SkiaWheelPicker` |

The additional targets are checked by concrete type. Rectangular `SkiaShape` variants such as `SkiaFrame` follow the rectangular shape rule. Switches, checkboxes, radio buttons, sliders, progress and loading indicators can be children of a decorated card. Arbitrary paths and asymmetric radii are outside the supported geometry.

The direct SkiaSharp connector supports MAUI views, not drawn nodes. If the developer chose SkiaSharp but requests a drawn target, explain the requirement and resolve the engine/target choice with them; do not install a second connector or silently switch engines. Existing DrawnUI use is context, not permission to change the app's setup.

### Preserve the existing canvas

For an app already calling UseDrawnUi, keep that call/configuration and add:

```csharp
using DotMotion;
builder.UseDotMotionDrawnUI(initializeDrawnUI: false);
```

For a new DrawnUI initialization in a selected DrawnUI app, UseDotMotionDrawnUI() initializes it. Register one DotMotion engine, not both variants. Do not replace existing Canvas/handlers, silently change cache/rendering mode, or create a canvas per effect. Preserve font/input configuration and normal canvas ownership/disposal. The connector's post-effect adapter and lifecycle subscriptions are supplied by the NuGet; do not reproduce lab-only lifecycle code.

### Canvas acceleration for animated drawn controls

When the target is inside an **existing DrawnUI Canvas**, inspect that canvas's `RenderingMode`. In the tested DrawnUi.Maui 1.10.7.9 API, `Default` is software rendering. An animated scene can visibly stutter in this mode. Request hardware acceleration for a new animated canvas:

```xml
<draw:Canvas RenderingMode="Accelerated">
    <!-- Keep the existing drawn scene and its controls. -->
</draw:Canvas>
```

For an existing software canvas, explain this tradeoff and change the mode only when consistent with the developer's request; preserve deliberate CPU/cache choices. Do not replace the scene or create one canvas per decorated child. Connector registration alone does not switch an existing scene to GPU. `Accelerated` requests GPU rendering; verify support and actual behavior on the target device, including scrolling, input and resume. In a physical iOS/Android acceptance app, requesting acceleration resolved the reported visible stutter; this is not a measured FPS guarantee or a general benchmark.

This check applies to **drawn controls on an app-owned canvas**. When the DrawnUI connector decorates ordinary native MAUI views, DotMotion creates its own accelerated surfaces; the consumer does not need to add a Canvas. If stutter persists, inspect effect count, visible surface sizes and backend before changing unrelated settings.

Use the real package namespace, not the old prototype facade:

```xml
xmlns:draw="http://schemas.appomobi.com/drawnUi/2023/draw"
xmlns:dotmotion="clr-namespace:DotMotion.Effects;assembly=DotMotion.BorderBeam.Maui"
```

Fragments for the existing drawn scene (binding names are illustrative):

```xml
<draw:SkiaShape Type="Rectangle" CornerRadius="20" Padding="20"
                dotmotion:BorderBeam.IsEnabled="True">
    <draw:SkiaLabel Text="Your drawn card" />
</draw:SkiaShape>

<draw:SkiaButton Text="Continue" CommandTapped="{Binding ContinueCommand}"
                 CornerRadius="20"
                 dotmotion:BorderBeam.IsEnabled="True"
                 dotmotion:BorderBeam.Palette="Ocean" />

<draw:SkiaEditor Text="{Binding Message, Mode=TwoWay}" MaxLines="1"
                 CornerRadius="20"
                 dotmotion:BorderBeam.IsEnabled="True" />
```

For multiline use the editor's existing MaxLines setting (for example 4). Preserve the app's radius/padding/stroke and bindings; example styling is not a requirement to overwrite them. Other appearance properties/Colors work as in the native attached API. Nonempty custom colors override Palette and are not limited to three entries; clear the collection to return to Palette.

### Images, layouts, viewports and wheel picker

Apply the attached property to the existing node, for example:

```xml
<draw:ContentLayout Padding="16" Margin="16" HeightRequest="88"
                    HorizontalOptions="Fill" VerticalOptions="Center"
                    BackgroundColor="#E5EDF8"
                    dotmotion:BorderBeam.IsEnabled="True"
                    dotmotion:BorderBeam.Palette="Ocean">
    <draw:SkiaLabel Text="DrawnUI ContentLayout" TextColor="#18243B"
                    VerticalOptions="Center" />
</draw:ContentLayout>
```

- Images and layouts start with a square contour. If the app already clips a control to uniform rounded corners, set `dotmotion:BorderBeam.CornerRadius` to the same value. BorderBeam leaves the app's clipping geometry under app control. An image button can use a regular `SkiaButton` with image content.
- Scroll and carousel effects follow the outer viewport bounds. For virtualized cards, check that bindings to light appearance and activation follow the new item when a visual is reused. Test viewport movement and row recycling separately. Give a standalone scroll test its own vertical gesture area.
- The wheel keeps its existing selection binding. While its scroller moves, the light uses the fixed full-outline state. It restores normal motion when scrolling stops. `FocusFeedbackEnabled` controls that appearance.

### Interaction and boundaries

SkiaButton retains CommandTapped and its original interaction; pressure can brighten the inner glow. SkiaEditor focus produces a static full outline, width max(LineWidth, FocusLineWidth), initially at least 1.5 dp, with no breathing. With decorative IsActive off, focus can retain just the outline without halos. Disabling FocusFeedbackEnabled changes light feedback, not actual editor focus. Selected state and card gestures remain app-owned.

RemoveNativeBorder/InputHorizontalPadding affect native MAUI inputs only; they do not remove a drawn editor's stroke or change its padding. If an existing drawn style has an unwanted stroke, discuss changing that style explicitly rather than claiming the native options remove it.

The overlay follows the supported bounds/radius; CornerRadius changes light and does not create a content clip. Parent clipping can limit the outer halo. The mixed scene may also contain native MAUI decorations with separate surfaces; do not claim one canvas for the entire page.

### Verification

Check commands, text TwoWay binding, actual keyboard/caret/selection, alignment/full focus outline, fast scroll, Active/Motion and removal/re-enable on the changed controls. Keep plain controls unchanged. No internal DrawnSession, telemetry hooks or friend-assembly diagnostics are required for consumer integration.

Use the validation record for the installed version. Distinguish simulator checks, physical runs, and Release/AOT validation. If the app has no existing DrawnUI scene, validate the requested native MAUI targets.

## Troubleshooting and removal

- Missing light: check registration, selected connector, IsEnabled, nonzero bounds, visible layers and active/focus state.
- Still light: check IsAnimating, input focus and system reduced motion. The package handles app lifecycle and reduced motion; do not add a competing animation timer to work around these states.
- Clipped outer halo: check GlowPadding and ancestor clipping. Attached GlowPadding extends drawing bounds; it does not reserve layout spacing or defeat clipping. Increase drawing room only as needed and preserve an existing usable layout.
- Radius mismatch: CornerRadius changes light only. Infer supported uniform corners with -1 or agree an explicit matching radius; do not silently alter native styles. The platform-default Button radius may still differ from the 16 dp fallback.
- Double frame or text inset: use opt-in native options only when requested. For a drawn editor, edit its own stroke/padding only with the developer's design intent.
- Remove: set the attached IsEnabled to false or remove the attached properties, preserving the original control. Remove connector registration/package references only when no other DotMotion usage needs them; do not remove shared DrawnUI or SkiaSharp dependencies that the app still uses.

Report exact packages, setup/XAML changes, checks completed and untested targets. Do not present builds as physical validation, transfer historical performance claims to this app or call drawing callbacks presented FPS. Wrapper GetSurfaceSnapshot is public; private attached/lab diagnostics are not a consumer API.
