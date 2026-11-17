---
name: dotmotion-borderbeam-maui
description: Install, customize, or remove DotMotion BorderBeam on existing MAUI views or supported DrawnUI cards, buttons and editors, choosing one connector. Use for BorderBeam integration, not general DrawnUI development or Uno.
---

# DotMotion BorderBeam for MAUI

Read [the integration reference](references/integration.md) for setup, XAML, appearance and native interaction. For drawn targets, also read [the DrawnUI integration reference](references/drawn-controls.md).

## Choose engine and version

Inspect the target project's frameworks, packages and MauiProgram. Honor the developer's chosen engine and integration format. If the engine is unspecified, explain the existing setup and ask once which connector they want before installing it. An existing dependency is context, not an instruction to switch engines. Separate test apps may intentionally choose different engines.

Install `HorusStudio.DotMotion.BorderBeam.Maui` and exactly one shared connector: `HorusStudio.DotMotion.Maui.SkiaSharp` or `HorusStudio.DotMotion.Maui.DrawnUI`. Core arrives transitively. Both use Skia primitives; DrawnUI uses Skia internally, while selecting the direct connector must not introduce DrawnUI.

Use the exact version requested for the integration. For a private candidate, use the supplied local feed and confirm its package metadata. For a published release, verify the matching packages on NuGet.org. Keep effect, Core and connector aligned. Use the validation record for the exact version when reporting tested platforms.

The current packages target .NET 10 iOS and Android. Preserve other project TFMs; discuss conditional integration or unsupported targets rather than silently deleting them to make restore pass.

## Check compatibility before installing

Verify the app resolves MAUI Controls 10.0.80 or higher and can use SkiaSharp 4.148.0 or higher with either connector. Follow the [preflight in the integration reference](references/integration.md#dependency-preflight) before editing package references. Report which file or dependency controls an incompatible version and flag SkiaSharp 3.x source migration. Resolve the migration with the developer before changing unrelated drawing code, a shared dependency pin or the toolchain.

## Integrate existing native content

Prefer attached properties when the task is to decorate an existing control with a compatible parent. Use the wrapper when requested or when its optional card/input/button presets are the intended behavior. Do not add a Grid per element automatically or replace the native Button/Entry just to add light.

Attached namespace: `clr-namespace:DotMotion.Effects;assembly=DotMotion.BorderBeam.Maui`; minimal use: `dotmotion:BorderBeam.IsEnabled="True"`. The wrapper lives in `DotMotion`; prefer `clr-namespace:DotMotion;assembly=DotMotion.BorderBeam.Maui` for a self-contained Debug/Release example. The optional `urn:dotmotion` schema requires a C# reference to the effect assembly for XamlC discovery; connector registration alone does not provide it. Use different aliases when both appear in one page.

Register the chosen connector once with UseDotMotionSkiaSharp or UseDotMotionDrawnUI. Preserve existing DrawnUI initialization; use `UseDotMotionDrawnUI(initializeDrawnUI: false)` when the app already calls UseDrawnUi. No per-control Backend is required.

Keep native commands, gestures, bindings and text editing. Start with existing styles; enable RemoveNativeBorder or InputHorizontalPadding only when the developer requests or agrees to that appearance change. The attached API observes Button pressure and editing/open state of Entry, Editor, SearchBar, Picker, DatePicker and TimePicker, but does not add a card action or persistent Selected state. RemoveNativeBorder explicitly and reversibly removes only the decorated supported input’s native frame. InputHorizontalPadding is an opt-in uniform minimum horizontal inset; -1 preserves native spacing (Entry with RemoveNativeBorder retains its 12 dp convenience default). Wrapper presets are optional and differ from attached feedback; consult the reference rather than copying page handlers or remapping all inputs globally.

## Existing DrawnUI nodes

For preview.18, the DrawnUI connector also decorates images, common layouts, scroll and carousel viewports, and the wheel picker. Check the supported type list and geometry rules in the DrawnUI integration reference for the requested package version. Identify whether the app uses native MAUI views or controls drawn inside a DrawnUI scene.

Use the same attached namespace and properties, and keep the existing Canvas, parent, handler, cache, commands and text bindings. Do not insert a LabCanvas, copy renderer sources, replace native controls with drawn equivalents, or create a Canvas per effect. The connector supplies the node adapter. The wrapper still hosts MAUI View content; it is not a wrapper for arbitrary SkiaControl nodes.

Respect native-only options: RemoveNativeBorder/InputHorizontalPadding do not restyle SkiaEditor. Editor focus, wheel scrolling and button pressure affect the light. Preserve the consumer styles. Drawn cards preserve app-owned gestures and Selected state. For exact setup, examples and bounds, read the drawn reference above.

## Verify the actual integration

Restore/build the consuming project and inspect its resolved package graph. Confirm the chosen exact versions and absence of the other DotMotion connector. Unrelated pre-existing DrawnUI dependencies may remain valid. Preserve the app's container spacing and clipping decisions; do not copy rendering sources or internal lab diagnostics into it.

When runtime access is available, check light alignment, native interaction, pause/activation, scroll and input focus for the changed views. Wrapper GetSurfaceSnapshot is public; attached diagnostics used by the private harness are internal and are not a consumer API. Drawing callbacks are not presentation FPS.

Report packages, changed setup/XAML, checks and untested targets. Distinguish clean build, simulator, physical functional validation and performance measurements.
