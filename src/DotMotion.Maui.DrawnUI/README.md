# HorusStudio.DotMotion.Maui.DrawnUI

Shared rendering connector for .NET 10 MAUI on iOS and Android.

Install this connector with a DotMotion effect package and call `UseDotMotionDrawnUI()` once after UseMauiApp. All compatible effects share this app-level renderer. The connector has no dependency on BorderBeam or any other individual effect.

Uses a real DrawnUI Canvas with accelerated rendering and a custom SkiaControl.Paint. Native MAUI content remains below the decorative canvas. DrawnUI uses Skia internally. Pass initializeDrawnUI: false when the app already initializes DrawnUI itself.

The surface is transparent and does not process touches. Passive snapshots count drawing callbacks and observe the graphics backend; they are not presentation FPS or GPU timings. The effect owns the drawing, while this connector owns its native surface and subscriptions.

## iOS native scrolling

DotMotion private canvases override DrawnUI’s public rendering-loop hook with an on-demand CADisplayLink in Common run-loop modes. This keeps the effect drawing during native UIKit scroll gestures without reflection or changing DrawnUI’s global clock. The link pauses when there is no drawing work and is invalidated on handler disconnection/disposal. Other DrawnUI canvases are unchanged.


## Existing DrawnUI controls

BorderBeam attached properties support rectangular `SkiaShape` cards, `SkiaButton` and `SkiaEditor` (single or multiline), plus `SkiaImage`, `SkiaLayout`, `ContentLayout`, `SkiaGrid`, `SkiaStack`, `SkiaRow`, `SkiaWrap`, `SkiaLayer`, `SkiaScroll`, `SkiaCarousel` and `SkiaWheelPicker` in an existing Canvas.

For images and layouts, the effect follows the view bounds. Set `BorderBeam.CornerRadius` to match a uniform clip already set by the app. The effect follows the viewport of a scroll or carousel. The wheel uses a static full outline while scrolling, and resumes its normal effect after stopping. `RemoveNativeBorder` and `InputHorizontalPadding` apply only to native MAUI inputs.

The adapter uses public `ActionOverlayEffect`/`PostAnimators` on the existing node and standard `Canvas`. It does not replace its parent, handler, cache, rendering mode, commands or input style. Nodes in the same region share their original canvas; no wrapper or canvas is created per drawn target. Native MAUI decorations keep their separate surfaces. Native-only frame/padding options do not modify a drawn editor.

On iOS a reference-counted Common display-link supplements the existing canvas loop during native scroll tracking. It uses public visibility/in-flight draw guards, pauses when idle/inactive, and is released with the last decoration. It does not replace the framework/global loop. Page/window subscriptions observe lifecycle automatically; the consumer supplies no foreground hooks.

Custom consumer handlers are preserved. The adapter does not globally suppress notifications from arbitrary DrawnUI canvases or promise to repair unrelated framework/handler thread issues.
