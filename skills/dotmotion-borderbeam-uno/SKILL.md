---
name: dotmotion-borderbeam-uno
description: Install, customize, or remove DotMotion BorderBeam on existing Uno Platform controls using the Skia renderer on iOS and Android. Use for Uno BorderBeam integration, not MAUI connector setup or general Uno development.
---

# DotMotion BorderBeam for Uno

Read [the integration reference](references/integration.md) for package setup, supported targets, the 24 attached properties and examples. Apply the real package to existing controls; do not copy renderer sources or approximate the effect.

## Choose package and compatibility

Inspect the Uno project, target frameworks, renderer, package management and NuGet sources before editing. Install only `HorusStudio.DotMotion.BorderBeam.Uno`: Uno uses its existing Skia renderer, without DotMotion MAUI Core, a MAUI connector, DrawnUI, `MauiProgram` registration or a new `UseDotMotion...` call.

Use the exact version requested or supplied. The reference documents private preview.8, not an assertion of public availability. For a private kit, use its local feed and verify the package metadata. For a public release, verify that the requested version exists on NuGet.org before recommending its install command. Preserve existing sources and central package management. Do not publish a package as part of integration.

The documented scope is .NET 10 Uno with the Skia renderer on iOS and Android. Uno.Sdk 6.7.45, Uno.WinUI 6.7.359 and SkiaSharp 3.119.2 are the tested baseline, not a promise for every later version. Do not apply the MAUI SkiaSharp 4.x requirement to Uno. Report dependency conflicts before changing unrelated pins or the toolchain. Preserve other target frameworks and discuss conditional integration when needed; desktop and WebAssembly are outside this release's validated scope.

## Decorate existing content

Declare `xmlns:dotmotion="using:DotMotion.Effects"` and add `dotmotion:BorderBeam.IsEnabled="True"` to a supported existing target. Preserve dimensions, fonts, backgrounds, native corner radius, styles, templates, commands, bindings and events unless the requested design requires a change.

Find a `Grid` ancestor inside the same scrolling region. The Uno host search stops at scroll/list/carousel boundaries. Reuse an existing suitable Grid; do not insert one per element automatically. If none exists, explain the small host change needed rather than silently moving controls into a different scroll region. A shared Grid can host decorated and undecorated siblings. Keep its row/column layout intact.

For virtualized rows, keep the host Grid inside the item template and bind activation to each item's data. Distinguish decorating a viewport from decorating its rows. Preserve recycling and test that the effect follows the current item after scrolling.

Only rectangular contours with uniform corners are supported. `CornerRadius=-1` infers supported uniform native corners; `0` explicitly means square corners. A nonnegative effect radius does not change the control's own shape or clipping. Match a requested radius to the existing shape, or explain the mismatch; do not rewrite the native radius merely to demonstrate the effect. Outer glow needs drawing room and compatible ancestor clipping; `GlowPadding` does not add layout spacing or defeat clipping.

## Appearance and interaction

Keep defaults unless the user asks for changes. Use `Colors` for an arbitrary nonempty collection of `Windows.UI.Color`; it overrides `Palette`. An empty/null collection restores the preset. Update collections on the UI thread. Do not assume the demo's Unlock Spectrum colors are the built-in Spectrum palette.

Use `IsActive` for app-owned visibility/loading and `IsAnimating` for paused motion. The package follows system reduced-motion settings and app lifecycle. Focus feedback can show the effect even when `IsActive` is false. Use `FocusFeedbackEnabled=false` only if the requested behavior requires disabling that feedback.

Supported inputs observe focus or picker-open state; `IsEditing` supports an app-managed editor/picker. Focus uses a static full outline with a minimum `FocusLineWidth`; buttons can brighten while pressed. BorderBeam does not create business selection state or replace an existing command. Preserve native interaction and app-owned Selected state.

Uno has no `RemoveNativeBorder` or `InputHorizontalPadding` properties. Keep native field styles by default. If a single outline or different inset is requested, adjust that field's Uno style/resources locally as shown in the reference, without globally restyling unrelated fields.

## Verify and report

Restore/build the actual consuming app using its existing toolchain. Verify the resolved Uno package version and absence of accidentally added MAUI connectors. Where runtime access is available, check alignment, corners, press, editing, scroll/recycling, Active/Motion, resume and reduced motion for the changed controls.

Report changed setup/XAML, package version, completed checks and untested platforms. A valid skill or successful build is not a physical-device validation or a performance measurement.
