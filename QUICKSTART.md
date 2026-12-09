# BorderBeam Quickstart

Choose [.NET MAUI](#net-maui) or [Uno Platform](#uno-platform). The package references below pin the 1.0.0 release candidate for both platforms. See [shared customization](#customize-borderbeam-on-maui-and-uno) after installation. Before publication, add the supplied candidate `.nupkg` folder as a local source in your app’s `NuGet.Config`, keeping NuGet.org for dependencies. After 1.0.0 is published and indexed, install from NuGet.org without that local source. Do not assume the candidate is already public.

## .NET MAUI

Add BorderBeam to an existing card in a .NET 10 MAUI app targeting iOS 15 or later or Android 6.0 (API 23) or later. The standard MAUI template also includes desktop targets. For a new project that follows this quickstart, replace the template's `TargetFrameworks` declarations with the mobile targets you intend to run.

```xml
<TargetFrameworks>net10.0-android;net10.0-ios</TargetFrameworks>
```

For Android, check that the Android-specific `SupportedOSPlatformVersion` in the project is at least `23.0`. A production app with shared desktop targets needs platform-conditional integration.

### 1. Add the packages

Check that your app uses `Microsoft.Maui.Controls` 10.0.80 or newer. If the template's `Version="$(MauiVersion)"` resolves an older version, set `<MauiVersion>10.0.80</MauiVersion>` in the app's project property group, or update the corresponding setting where your project manages versions. Review any existing SkiaSharp 3.x references before changing versions. The current package graph requires SkiaSharp 4.148.0 or newer through Core, with either connector.

Choose one rendering connector. The example uses SkiaSharp. Use the same DotMotion version in both references. Core is restored transitively.

```xml
<ItemGroup>
    <PackageReference Include="HorusStudio.DotMotion.BorderBeam.Maui" Version="[1.0.0]" />
    <PackageReference Include="HorusStudio.DotMotion.Maui.SkiaSharp" Version="[1.0.0]" />
</ItemGroup>
```

If you choose DrawnUI, use `HorusStudio.DotMotion.Maui.DrawnUI` as the connector reference.

### 2. Register the connector

In `MauiProgram.cs`, import `DotMotion` and add the registration after your existing `UseMauiApp<App>()` call and before `builder.Build()`.

```csharp
using DotMotion;

// After UseMauiApp<App>() and before Build():
builder.UseDotMotionSkiaSharp();
```

For DrawnUI, use `builder.UseDotMotionDrawnUI()` instead. If your app already calls `UseDrawnUi()`, keep that call and register the connector with `builder.UseDotMotionDrawnUI(initializeDrawnUI: false)`.

### 3. Light up a card

Add the `dotmotion` namespace to your existing XAML page and set `dotmotion:BorderBeam.IsEnabled="True"` on a control inside its existing compatible layout. This standalone layout shows the available space around the card.

```xml
<ContentPage xmlns="http://schemas.microsoft.com/dotnet/2021/maui"
             xmlns:dotmotion="clr-namespace:DotMotion.Effects;assembly=DotMotion.BorderBeam.Maui">
    <Grid Padding="24">
        <Border StrokeShape="RoundRectangle 16"
                VerticalOptions="Center"
                dotmotion:BorderBeam.IsEnabled="True">
            <Label Text="Recent activity" Padding="16" />
        </Border>
    </Grid>
</ContentPage>
```

When editing an existing page, keep its `x:Class` and other namespaces. Run the app on iOS or Android and check that the gradient moves around the card. If it stays still, check the system's reduced-motion setting.

### Optional DrawnUI example

With the DrawnUI connector, apply the same attached property to an existing `ContentLayout` in your DrawnUI Canvas. This example uses a square contour. For a view with a uniform rounded clip, set `dotmotion:BorderBeam.CornerRadius` to the same value in device-independent units. BorderBeam draws the light around that contour while the app owns the content clip.

```xml
xmlns:draw="http://schemas.appomobi.com/drawnUi/2023/draw"
```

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

### 4. Make it fit your app

For a different color preset, add `dotmotion:BorderBeam.Palette="Ocean"` to the card. To show light while the app loads, bind `dotmotion:BorderBeam.IsActive="{Binding IsLoading}"` to your existing view model. To pause motion and keep the light visible, use `dotmotion:BorderBeam.IsAnimating="False"`.

If you install the effect on a button or entry, keep its existing command or text binding. Setting the attached `dotmotion:BorderBeam.IsEnabled="False"` removes the decoration while the original control remains available.

### MAUI troubleshooting

- **NU1605 for MAUI or SkiaSharp.** Check the effective version from your project or central package file. Bring the direct reference into line with the package minimum and build again. Migrating from SkiaSharp 3 may also require updating existing drawing code.
- **No renderer registered.** Confirm that the connector reference and the registration in `MauiProgram.cs` match.
- **The entry outline sits inside the visible frame.** BorderBeam follows the control that owns the attached properties. For an `Entry` inside a padded `Border`, use `InputHorizontalPadding` on the field if you can move the inset there. To illuminate the outer frame, apply the effect to the `Border`. Bind the outer effect’s `IsActive` to the field’s focus if the frame should light up while editing.
- **Outer glow is clipped.** Check the space around the card and the parent layout's clipping. Keep the layout's existing spacing if it already leaves room for the glow.

## Uno Platform

This branch prepares BorderBeam Uno 2.0.0 for .NET 10 iOS/Android, using `Uno.Sdk` 7.0.22, Uno.WinUI 7.0.65 and SkiaSharp 4.156.0. Public Uno package 1.0.x remains for Uno 6.7 and is not compatible with Uno 7 at runtime. Verify that 2.0.0 is published on NuGet.org before installing it; preparing or merging this branch does not publish it. MAUI packages are unchanged.

### 1. Add the package

Add the reference to your Uno app project. If your project uses central package management, put the version in `Directory.Packages.props` and omit the `Version` attribute from the `PackageReference`.

```xml
<ItemGroup>
    <PackageReference Include="HorusStudio.DotMotion.BorderBeam.Uno" Version="[2.0.0]" />
</ItemGroup>
```

The Uno package uses the app’s Skia renderer directly.

### 2. Light up an existing control

Add the namespace to your page and enable the effect on a control with a `Grid` ancestor in the same scrolling region.

```xml
<Page xmlns="http://schemas.microsoft.com/winfx/2006/xaml/presentation"
      xmlns:dotmotion="using:DotMotion.Effects">
    <Grid Padding="24">
        <Border CornerRadius="16"
                Background="#243149"
                Padding="16"
                VerticalAlignment="Center"
                dotmotion:BorderBeam.IsEnabled="True">
            <TextBlock Text="Recent activity" Foreground="White" />
        </Border>
    </Grid>
</Page>
```

Keep the `x:Class` and other namespaces on your existing page. For a row template, use a `Grid` inside that template as the host so the effect follows the recycled row. Keep some space around the decorated control if you want to show the outer glow.

### 3. Control motion and focus

Bind `dotmotion:BorderBeam.IsActive="{Binding IsLoading}"` to the app’s loading state. Use `dotmotion:BorderBeam.IsAnimating="False"` to keep a still effect, or set `dotmotion:BorderBeam.IsEnabled="False"` to remove the decoration. For an app-managed editor or picker, bind `IsEditing` to its open state.

If you want one outline on a `TextBox`, remove its own stroke locally. This leaves other text fields’ styles available.

```xml
<TextBox CornerRadius="12" BorderThickness="0"
         dotmotion:BorderBeam.IsEnabled="True">
    <TextBox.Resources>
        <Thickness x:Key="TextControlBorderThemeThicknessFocused">0</Thickness>
    </TextBox.Resources>
</TextBox>
```

If the effect stays still while active, check the system’s reduced-motion setting. If it is missing, verify that the target has a `Grid` ancestor inside its own scroll region and that the app uses Uno’s Skia renderer.

## Customize BorderBeam on MAUI and Uno

After enabling BorderBeam, use the same attached property names with both MAUI connectors and with Uno. For example, these settings show only the inner glow. They use the Ocean palette and turn off breathing while allowing the gradient to keep moving.

```xml
dotmotion:BorderBeam.IsEnabled="True"
dotmotion:BorderBeam.Palette="Ocean"
dotmotion:BorderBeam.LineEnabled="False"
dotmotion:BorderBeam.InnerGlowEnabled="True"
dotmotion:BorderBeam.OuterGlowEnabled="False"
dotmotion:BorderBeam.InnerGlowSize="44"
dotmotion:BorderBeam.PulseAmount="0"
```

| Settings | What to change |
| --- | --- |
| `LineWidth`, `LineOpacity`, `LengthRatio` | Set line width, resting line opacity (0 to 1), and the fraction of the perimeter that lights up. Use `LengthRatio="1"` for the full perimeter. |
| `InnerGlowSize`, `InnerGlowOpacity` | Adjust how far the glow reaches inward and how bright it is. |
| `OuterGlowSize`, `OuterGlowOpacity`, `GlowPadding` | Adjust the outer halo and the space reserved for drawing it. |
| `Duration`, `PulseAmount`, `PulseDuration` | Set seconds per circuit, breathing intensity, and seconds per breath. |
| `CornerRadius` | Match a uniform corner radius or use `-1` to infer it from the control. |
| `FocusFeedbackEnabled`, `FocusLineWidth`, `PressFeedbackEnabled` | Configure the focus outline and the visual response to pressing a supported button. |

The defaults use the Spectrum palette, a 1 dp line at 0.55 opacity, and a 47% beam that completes a circuit in 2.6 seconds. The inner glow is 16 dp at 0.55 opacity, and the outer glow is 4 dp at 0.16 opacity with 8 dp of drawing space. Breathing starts off. The resting line opacity leaves both glow settings alone. When focus feedback is enabled, the input still shows a full-strength outline using the selected colors.

### Use custom colors

Bind `dotmotion:BorderBeam.Colors="{Binding BeamColors}"` to an observable collection of your framework’s color type. Custom colors take precedence over `Palette` while the collection contains colors. Clear the collection on the UI thread to restore the preset. You can also call `SetColors` in code.

```csharp
// .NET MAUI
DotMotion.Effects.BorderBeam.SetColors(card, new()
{
    Microsoft.Maui.Graphics.Color.FromArgb("#60E6FF"),
    Microsoft.Maui.Graphics.Color.FromArgb("#7E5CFF"),
    Microsoft.Maui.Graphics.Color.FromArgb("#FF60A3"),
});

// Uno Platform
DotMotion.Effects.BorderBeam.SetColors(card, new()
{
    Windows.UI.Color.FromArgb(255, 96, 230, 255),
    Windows.UI.Color.FromArgb(255, 126, 92, 255),
    Windows.UI.Color.FromArgb(255, 255, 96, 163),
});
```

### Tune the inner glow

For a softer edge, reduce `InnerGlowSize`. Try a smaller value on a shorter or narrower control. If breathing is enabled, check the halo at its largest size. See the [private preview validation](docs/validation.md) for the 44 dp and 70 dp device checks.
