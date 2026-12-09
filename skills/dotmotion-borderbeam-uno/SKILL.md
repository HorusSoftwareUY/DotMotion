---
name: dotmotion-borderbeam-uno
description: Install, customize, or remove DotMotion BorderBeam on existing Uno Platform controls using the Skia renderer on iOS and Android. Use for Uno BorderBeam integration, not MAUI connector setup or general Uno development.
---

# DotMotion BorderBeam for Uno

Self-contained integration instructions. No companion Markdown files are required. Apply the real NuGet to existing Uno controls; do not copy renderer sources or approximate the effect.

Public skill URL: https://skills.horus.com.uy/dotmotion-borderbeam-uno

## Compatibility and scope

Inspect the Uno project, target frameworks, renderer, package management and NuGet sources before editing. Install only `HorusStudio.DotMotion.BorderBeam.Uno`: Uno uses its existing Skia renderer, without DotMotion MAUI Core, a MAUI connector, DrawnUI, `MauiProgram` registration or a new `UseDotMotion...` call.

Install from NuGet.org; no private ZIP, local feed or renderer source is needed. Preserve existing sources, package source mapping and central package management. Do not publish a package as part of integration.

## Select the package version

For a new integration, query NuGet.org at integration time and select the latest **listed stable release compatible with the app’s Uno major version** of the effect package. Exclude all prereleases (including alpha, beta, preview and RC); compare versions using NuGet version precedence, not text ordering. Use the NuGet.org package page or NuGet V3 metadata to verify the version is published and listed. The flat-container version index also includes unlisted versions, so it is not sufficient by itself to establish which release to recommend.

Honor an explicitly requested version after verifying its availability and compatibility. If the project already references DotMotion (including through central package management or a lock file), preserve its intentional version selection. Report any newer stable release, but do not upgrade or downgrade it unless the developer requests that change. If NuGet.org cannot be checked, explain the limitation and ask for a confirmed version; do not guess from examples, cached knowledge or the historical baselines below.

Before editing package references, inspect the selected release's supported frameworks, dependency metadata and release notes for compatibility with the app. The baselines in this skill describe tested releases, not a guarantee about every future release. Use the compatibility matrix below when choosing a release line. Report when that requires an older stable line; never upgrade or downgrade the app’s Uno toolchain implicitly. If no listed stable release supports the app, explain the conflict and ask how to proceed.

Resolve the version once per integration and pin that concrete version in the app project or its existing `Directory.Packages.props`. Do not write `latest`, a floating `*`, an unresolved placeholder or an open-ended version range into the project. Preserve existing package-management conventions. In the templates below, replace `RESOLVED_VERSION` with the verified concrete version **before** executing commands or writing project files. Report the chosen version and whether it was newly selected or preserved.

For Uno, resolve `HorusStudio.DotMotion.BorderBeam.Uno` independently. Do not install or align it with the MAUI Core/connectors.

Inspect the Uno major version before selecting a package. Public BorderBeam Uno 1.0.x was built for Uno 6.7 (Uno.Sdk 6.7.45, Uno.WinUI 6.7.359, SkiaSharp 3.119.2) and is binary-incompatible with Uno 7: it can compile but crash at startup while loading old Uno assemblies. Do not install it into an Uno 7 app, downgrade the app silently, or add old Uno DLLs as a workaround. BorderBeam Uno 2.0.x targets Uno 7; the tested baseline is Uno.Sdk 7.0.22, Uno.WinUI 7.0.65 and SkiaSharp 4.156.0. For Uno 6.7 apps use the latest compatible listed 1.0.x release, preserving an existing intentional version unless an upgrade was requested. Verify that a compatible 2.0.x release is actually listed on NuGet.org before recommending it for Uno 7; this documentation is not proof of publication. Do not use the local 2.0.0-uno7-test candidate unless explicitly supplied or requested. Never interpret “latest stable” as permission to cross an incompatible Uno major version. The scope remains .NET 10, iOS and Android, using Uno’s Skia renderer. Report dependency conflicts before changing unrelated pins or the toolchain. Preserve other target frameworks and discuss conditional integration when needed; desktop and WebAssembly are outside this release's validated scope.

Preserve existing dimensions, fonts, backgrounds, native corner radius, styles, templates, commands, bindings and events unless the requested design requires a change. Find and reuse the suitable Grid host described below; do not insert one per element automatically or move content across scroll boundaries.

## Package and installation

Install `HorusStudio.DotMotion.BorderBeam.Uno` at the version resolved above. Match the selected release to the app’s Uno major version as described above; verify its actual dependencies instead of applying the MAUI SkiaSharp requirement. iOS and Android with Uno's Skia renderer are in scope.

Reference template: substitute the resolved version in the app project (or put the version in `Directory.Packages.props` for central package management):

```xml
<ItemGroup>
    <PackageReference Include="HorusStudio.DotMotion.BorderBeam.Uno" Version="[RESOLVED_VERSION]" />
</ItemGroup>
```

Alternatively, run in the app project directory:

```sh
# Set this to the concrete version verified above; never run the placeholder.
DOTMOTION_VERSION='RESOLVED_VERSION'
dotnet add package HorusStudio.DotMotion.BorderBeam.Uno --version "$DOTMOTION_VERSION"
```

Ensure NuGet.org (`https://api.nuget.org/v3/index.json`) is enabled in the app's effective NuGet configuration. Do not force `--source` to NuGet.org: restore may also need private dependencies. If package source mapping routes `HorusStudio.DotMotion.*` to an old private/local feed, adjust only the conflicting DotMotion patterns so this public package resolves from NuGet.org. Preserve unrelated sources, credentials and mappings; do not disable package source mapping globally. No local feed or connector registration is required.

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

### Reconcile a requested radius before applying it

The attached default is `-1` (auto-detect), not 24. Inspect the existing Border/Control CornerRadius or Rectangle RadiusX/RadiusY described above. If the existing uniform radius is inferable and no different design is intended, leave the effect unset so inference follows it. Preserve intentional radius bindings and overrides.

If a generic prompt requests radius 24 but the existing target has radius 34, explain the mismatch and recommend auto-detection before applying the fixed value. A playground setting does not authorize changing the native shape. Ask for the intended outcome if it remains ambiguous: follow the existing shape, intentionally use a different light contour, or change the app's shape with authorization.

Uno falls back to square when inference is unavailable, unlike the native MAUI 16 dp fallback. Uno does not infer arbitrary clip paths from this property. For an app-owned uniform clip not represented by an inferable control radius, set an agreed matching effect radius explicitly; this still does not create a clip. Non-uniform radii are outside supported geometry. Verify all four corners at runtime when available and report alignment that could not be checked.

## Attached property defaults (24)

These are version 1.0.0 defaults. Lengths use logical units; durations use seconds. `IsEnabled` is false until the app opts in.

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

Preset names: Spectrum, Aurora, Ocean, Sunset, Ember, Rose, Meadow, Pastel, Moonlight, Graphite (10 presets).

Published **1.0.0** Spectrum uses the original stops `#E8391D`, `#FF4E73`, `#CA41D5`, `#7E4CF6`, `#5371FF`, `#33C7F1`. Published **1.0.1** aligns Spectrum to the approved DotMotion identity: `#47D4ED`, `#4E8AE1`, `#9E72F4`, `#E468B0`, `#F48783`, `#E9BC76`. These were previously called Unlock Spectrum in demos; there is no eleventh enum entry. For identity colors on 1.0.0, use the explicit Colors example below; on 1.0.1 with this definition, use Palette=Spectrum with Colors empty.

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

These are the approved identity stops, configured explicitly for the 1.0.0 baseline. They also define the updated Spectrum in 1.0.1. One or more custom colors are allowed; these six stops are an example. Bind Colors to a compatible observable collection if appropriate. Clearing it or calling `SetColors(BeamTarget, null)` restores Palette. Do not emit ellipses in generated color code.

## Appearance and app-owned state

Keep defaults unless the user asks for changes. Use `Colors` for an arbitrary nonempty collection of `Windows.UI.Color`; it overrides `Palette`. An empty/null collection restores the preset. Update collections on the UI thread. Use the version-specific Spectrum definition above rather than assuming 1.0.0 and 1.0.1 have the same stops.

Use `IsActive` for app-owned visibility/loading and `IsAnimating` for paused motion. The package follows system reduced-motion settings and app lifecycle. Focus feedback can show the effect even when `IsActive` is false. Use `FocusFeedbackEnabled=false` only if the requested behavior requires disabling that feedback.

Supported inputs observe focus or picker-open state; `IsEditing` supports an app-managed editor/picker. Focus uses a static full outline with a minimum `FocusLineWidth`; buttons can brighten while pressed. BorderBeam does not create business selection state or replace an existing command. Preserve native interaction and app-owned Selected state.

Uno has no `RemoveNativeBorder` or `InputHorizontalPadding` properties. Keep native field styles by default. If a single outline or different inset is requested, adjust that field's Uno style/resources locally as shown in the optional TextBox example below, without globally restyling unrelated fields.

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

## Remove and report

Set the attached IsEnabled to false or remove the attached properties without replacing the target. Remove the package only when no other effect usage needs it; preserve the app's Uno/Skia dependencies.

Report changed setup/XAML, exact package version, completed checks and untested platforms. A valid skill or successful build is not a physical-device validation or a performance measurement. Desktop and WebAssembly remain outside this release's validated scope.
