# BorderBeam on existing DrawnUI nodes

## Supported targets and engine

Use `HorusStudio.DotMotion.BorderBeam.Maui` and `HorusStudio.DotMotion.Maui.DrawnUI` at the same version. Core is transitive.

| Package version | Direct DrawnUI targets |
| --- | --- |
| `0.1.0-preview.17` | Rectangular `SkiaShape` cards, `SkiaButton`, `SkiaEditor` (one or multiple lines) |
| `0.1.0-preview.18` | The same targets plus `SkiaImage`, `SkiaLayout`, `ContentLayout`, `SkiaGrid`, `SkiaStack`, `SkiaRow`, `SkiaWrap`, `SkiaLayer`, `SkiaScroll`, `SkiaCarousel`, `SkiaWheelPicker` |

The additional targets are checked by concrete type. Rectangular `SkiaShape` variants such as `SkiaFrame` follow the rectangular shape rule. Switches, checkboxes, radio buttons, sliders, progress and loading indicators can be children of a decorated card. Arbitrary paths and asymmetric radii are outside the supported geometry.

The direct SkiaSharp connector supports MAUI views, not drawn nodes. If the developer chose SkiaSharp but requests a drawn target, explain the requirement and resolve the engine/target choice with them; do not install a second connector or silently switch engines. Existing DrawnUI use is context, not permission to change the app's setup.

## Preserve the existing canvas

For an app already calling UseDrawnUi, keep that call/configuration and add:

```csharp
using DotMotion;
builder.UseDotMotionDrawnUI(initializeDrawnUI: false);
```

For a new DrawnUI initialization in a selected DrawnUI app, UseDotMotionDrawnUI() initializes it. Register one DotMotion engine, not both variants. Do not replace existing Canvas/handlers, change cache/rendering mode, or create a canvas per effect. Preserve font/input configuration and normal canvas ownership/disposal. The connector's post-effect adapter and lifecycle subscriptions are supplied by the NuGet; do not reproduce lab-only lifecycle code.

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

## New DrawnUI targets in preview.18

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

## Interaction and boundaries

SkiaButton retains CommandTapped and its original interaction; pressure can brighten the inner glow. SkiaEditor focus produces a static full outline, width max(LineWidth, FocusLineWidth), initially at least 1.5 dp, with no breathing. With decorative IsActive off, focus can retain just the outline without halos. Disabling FocusFeedbackEnabled changes light feedback, not actual editor focus. Selected state and card gestures remain app-owned.

RemoveNativeBorder/InputHorizontalPadding affect native MAUI inputs only; they do not remove a drawn editor's stroke or change its padding. If an existing drawn style has an unwanted stroke, discuss changing that style explicitly rather than claiming the native options remove it.

The overlay follows the supported bounds/radius; CornerRadius changes light and does not create a content clip. Parent clipping can limit the outer halo. The mixed scene may also contain native MAUI decorations with separate surfaces; do not claim one canvas for the entire page.

## Verification

Check commands, text TwoWay binding, actual keyboard/caret/selection, alignment/full focus outline, fast scroll, Active/Motion and removal/re-enable on the changed controls. Keep plain controls unchanged. No internal DrawnSession, telemetry hooks or friend-assembly diagnostics are required for consumer integration.

Use the validation record for the installed version. Distinguish simulator checks, physical runs, and Release/AOT validation. If the app has no existing DrawnUI scene, validate the requested native MAUI targets.
