# DotMotion BorderBeam

Add an animated gradient around an existing control in .NET MAUI or Uno Platform. Use it on a card, button, text field, or other supported control while keeping the app’s layout and interactions.

By Horus Studio.

| App | BorderBeam package | Rendering |
| --- | --- | --- |
| .NET MAUI for iOS and Android | `HorusStudio.DotMotion.BorderBeam.Maui` `1.0.1` | Choose the SkiaSharp or DrawnUI connector. |
| Uno 6.7 for iOS and Android | `HorusStudio.DotMotion.BorderBeam.Uno` `1.0.1` | Uses the Uno Skia renderer. |
| Uno 7 for iOS and Android | `HorusStudio.DotMotion.BorderBeam.Uno` `2.0.0` (prepared; verify publication) | Requires Uno 7 and SkiaSharp 4. |

[Quickstart](QUICKSTART.md) · [Validation history](docs/validation.md)

MAUI and Uno 6.7 use the published 1.0.1 line. This branch prepares Uno 2.0.0 for Uno 7; merging does not publish packages. Do not install Uno 1.0.x into an Uno 7 app: it can compile but fail at startup. MAUI package versions are unchanged. See [Uno 7 compatibility](docs/uno7-compatibility.md) and [Release/AOT validation](docs/uno7-regression-release.md).

## First effect

Use the namespace for your framework on the existing XAML page.

```xml
<!-- .NET MAUI -->
xmlns:dotmotion="clr-namespace:DotMotion.Effects;assembly=DotMotion.BorderBeam.Maui"

<!-- Uno Platform -->
xmlns:dotmotion="using:DotMotion.Effects"
```

Apply the same attached property on either platform.

```xml
<Border dotmotion:BorderBeam.IsEnabled="True">
    <!-- Keep the existing content here. -->
</Border>
```

Bind `IsActive` to control when the light appears. Use `IsAnimating` to pause motion and keep the light visible. BorderBeam respects the system’s reduced-motion setting.

## Customize the effect

| Integration | Attached properties |
| --- | ---: |
| .NET MAUI with SkiaSharp | 25 |
| .NET MAUI with DrawnUI | 25 |
| Uno Platform with Skia | 24 |

All three integrations share 23 attached property names for appearance, motion, and interaction feedback. Use the same settings for presets and custom colors, the line and both glows, rotation speed, breathing, and focus or press feedback. See [shared XAML settings and color examples](QUICKSTART.md#customize-borderbeam-on-maui-and-uno).

MAUI adds `RemoveNativeBorder` and `InputHorizontalPadding` for supported fields. In Uno, configure the control’s border and padding in its XAML style and use `IsEditing` when your app manages the editing state.

Spectrum in 1.0.1 uses the approved DotMotion identity: `#47D4ED`, `#4E8AE1`, `#9E72F4`, `#E468B0`, `#F48783`, `#E9BC76`. Version 1.0.0 retains its original gradient; configure those stops with `Colors` to reproduce the identity on that version. There are still ten presets; custom colors remain optional.

## .NET MAUI

Install BorderBeam and one connector at the same DotMotion version.

- **SkiaSharp** renders the effect over existing MAUI controls with the direct connector.
- **DrawnUI** renders the effect over existing MAUI controls or directly on supported DrawnUI controls in a standard DrawnUI Canvas.

Core is restored as a dependency. The direct SkiaSharp connector installs without DrawnUI. See the [MAUI Quickstart](QUICKSTART.md#net-maui).

The `DotMotion.BorderBeam` wrapper is also available for MAUI layouts that need it.

- **MAUI controls:** cards and compatible groups, buttons and image buttons, images, rectangular shapes, text inputs, search fields and pickers, and supported scrolling viewports. Place text in a decorated `Border`.
- **DrawnUI controls:** rectangular `SkiaShape` cards, `SkiaButton` including buttons with image content, `SkiaEditor`, `SkiaImage`, `SkiaLayout`, `ContentLayout`, `SkiaGrid`, `SkiaStack`, `SkiaRow`, `SkiaWrap`, `SkiaLayer`, `SkiaScroll`, `SkiaCarousel`, and `SkiaWheelPicker`.

## Uno Platform

Install the Uno package in a .NET 10 app with Uno’s Skia renderer. Apply the effect to a control with a `Grid` ancestor in the same scrolling region. In a virtualized list, place the host `Grid` inside the item template. See the [Uno Quickstart](QUICKSTART.md#uno-platform).

- **Controls covered in the gallery:** `Border`, `ContentControl`, `Grid`, `StackPanel`, `VariableSizedWrapGrid`, `Canvas`, `Button`, `TextBox`, `ComboBox`, `AutoSuggestBox`, date and time pickers, `Image`, `Rectangle`, and supported scroll, list, and carousel viewports.
- **Compositions:** place text in a decorated `Border`, or place an image inside a decorated `Button`. Bind `IsEditing` when the app manages the open state of an editor or picker.

## Compatibility

This release covers iOS and Android. The effect follows rectangular bounds with uniform corners. Leave room around the control for an outer glow. Small controls such as switches, sliders, and progress indicators can sit inside a decorated group.

For previous device checks, see the [private preview validation](docs/validation.md) for the device results.

## Optional integration skills

- [MAUI and DrawnUI](skills/dotmotion-borderbeam-maui/SKILL.md): choose and register one MAUI connector and apply BorderBeam to existing native or supported drawn controls.
- [Uno Platform](skills/dotmotion-borderbeam-uno/SKILL.md): integrate the Uno package, reuse a suitable Grid host and customize appearance without changing the app's styles.

Each platform has one self-contained `SKILL.md`; there are no companion Markdown references to download. The MAUI file covers both SkiaSharp and DrawnUI, including native MAUI views and supported nodes in an existing DrawnUI Canvas. The Uno file covers the Uno package independently.

Download the selected `SKILL.md` and provide it as context to a compatible AI coding assistant. To install it in a project-local skill folder, keep the filename `SKILL.md`, for example `.agents/skills/dotmotion-borderbeam-maui/SKILL.md` or `.agents/skills/dotmotion-borderbeam-uno/SKILL.md`, according to the assistant's discovery rules. `agents/openai.yaml` is optional UI metadata; neither file depends on it. SkiaSharp and DrawnUI download options on a website can both point to the same MAUI skill.

## Publishing

NuGet publication is opt-in: a manual run on main with the publish checkbox enabled, or a push to main when `AUTO_PUBLISH=true`. Otherwise CI only verifies and packs. See the [publication setup and release procedure](docs/publishing.md).

## License

DotMotion BorderBeam is licensed under the [MIT License](LICENSE).
