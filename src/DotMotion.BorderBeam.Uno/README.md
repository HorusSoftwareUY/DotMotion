# DotMotion BorderBeam for Uno

Add an animated gradient around existing Uno Platform controls on iOS and Android using the Skia renderer. Version 2.0.0 targets .NET 10, Uno.Sdk 7.0.22, Uno.WinUI 7.0.65 and SkiaSharp 4.156.0.

**Compatibility:** BorderBeam Uno 2.0.x is for Uno 7 only. Public BorderBeam Uno 1.0.x targets Uno 6.7 and must not be installed into an Uno 7 app. Upgrading to Uno 7 requires the app migration described in the [Uno migration guide](https://platform.uno/docs/articles/migrating-to-uno-7.html); this library does not migrate the app or install a second renderer.

Add the following package reference to your Uno 7 app after verifying that this version is published on NuGet.org. The app uses its existing Skia renderer.

```xml
<PackageReference Include="HorusStudio.DotMotion.BorderBeam.Uno" Version="[2.0.0]" />
```

Declare `xmlns:dotmotion="using:DotMotion.Effects"` on your XAML page and apply the effect to an existing control that is inside a `Grid` in the same scrolling region.

```xml
<Grid Padding="16">
    <Button Content="Save"
            CornerRadius="12"
            dotmotion:BorderBeam.IsEnabled="True" />
</Grid>
```

Apply the effect to buttons, text inputs, search fields, pickers, containers, images, rectangular shapes and list, scroll or carousel viewports. Put text inside a `Border` and put an image inside an existing `Button` for an image button. Set `BorderBeam.CornerRadius` when the outline should match a custom uniform clip. For an app-managed editor or picker, bind `BorderBeam.IsEditing` to the open state. Leave room around the control for the outer glow. `IsActive` toggles the animation effect and `IsAnimating` pauses or resumes motion. While a button is pressed, its inner glow intensifies. While a text box has focus, BorderBeam displays a static full outline at least 1.5 logical units thick. Configure the text box's own border in your app's XAML to show a single outline.

BorderBeam reads the system motion preference when the effect mounts, when the preference changes and when the app returns to the foreground. With Reduce Motion on iOS or Remove Animations on Android, the border holds still and visibility changes apply immediately. Press and focus feedback remain available.

For virtualized rows, put the host `Grid` inside the item template and bind `IsEnabled` to the row data. The same effect can also outline the viewport of the list.

## Customize the light

Use the same attached property names in Uno and MAUI. This example shows a fixed-depth inner glow with a custom preset and no line or outer glow.

```xml
<Grid Padding="24">
    <Border CornerRadius="24" Background="#161A24" Padding="16"
            dotmotion:BorderBeam.IsEnabled="True"
            dotmotion:BorderBeam.Palette="Ocean"
            dotmotion:BorderBeam.LineEnabled="False"
            dotmotion:BorderBeam.OuterGlowEnabled="False"
            dotmotion:BorderBeam.InnerGlowSize="44"
            dotmotion:BorderBeam.PulseAmount="0">
        <TextBlock Text="Recent activity" />
    </Border>
</Grid>
```

| Properties | Use |
| --- | --- |
| `Palette`, `Colors` | Choose a preset or supply your own stops. Custom colors take precedence when the collection is nonempty. |
| `LineEnabled`, `LineWidth`, `LineOpacity`, `LengthRatio` | Show the line, set its width and resting opacity, and choose the illuminated fraction of the perimeter (0 to 1). |
| `InnerGlowEnabled`, `InnerGlowSize`, `InnerGlowOpacity` | Enable and tune the inward glow. |
| `OuterGlowEnabled`, `OuterGlowSize`, `OuterGlowOpacity`, `GlowPadding` | Enable and tune the outside glow and the space available for it. |
| `Duration`, `PulseAmount`, `PulseDuration` | Set seconds per circuit, breathing amplitude (0 to 1), and seconds per breath. |
| `FocusFeedbackEnabled`, `FocusLineWidth`, `PressFeedbackEnabled` | Configure the editing outline and the light response while a button is pressed. |

For custom colors, bind `BorderBeam.Colors` to an `ObservableCollection<Windows.UI.Color>`, or set that collection from code. Modify it on the UI thread.

```csharp
DotMotion.Effects.BorderBeam.SetColors(card, new()
{
    Windows.UI.Color.FromArgb(255, 96, 230, 255),
    Windows.UI.Color.FromArgb(255, 126, 92, 255),
    Windows.UI.Color.FromArgb(255, 255, 96, 163),
});
```

Set `BorderBeam.CornerRadius="-1"` to use the radius inferred from the control. Configure the input frame and padding through the app's Uno XAML styles and templates.

Licensed under MIT.

Spectrum retains the six approved DotMotion identity colors from the 1.0.1 release. Leave Colors empty to use the preset; custom Colors still take precedence.
