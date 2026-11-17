# HorusStudio.DotMotion.Maui.SkiaSharp

Shared rendering connector for .NET 10 MAUI on iOS and Android.

Install this connector with a DotMotion effect package and call `UseDotMotionSkiaSharp()` once after UseMauiApp. All compatible effects share this app-level renderer. The connector has no dependency on BorderBeam or any other individual effect.

Draws through SkiaSharp directly: Metal on iOS, OpenGL on Android. Does not depend on DrawnUI.

The surface is transparent and does not process touches. Passive snapshots count drawing callbacks and observe the graphics backend; they are not presentation FPS or GPU timings. The effect owns the drawing, while this connector owns its native surface and subscriptions.
