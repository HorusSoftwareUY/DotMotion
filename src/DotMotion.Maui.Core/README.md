# HorusStudio.DotMotion.Maui.Core

Shared contracts used by DotMotion MAUI effect packages and rendering connectors. Installed transitively; consumers normally install an effect plus one connector.

Contains drawing/surface interfaces, app-level renderer registration and passive callback diagnostics. Depends on MAUI and SkiaSharp drawing primitives, but not on SkiaSharp MAUI views or DrawnUI. Core is shared by effect groups; it is not a separate copy of each effect.

Applications must register one connector. Repeating the same renderer registration is idempotent; selecting two different renderers fails with a clear error. No global static renderer is shared between separate MauiApp service providers.


## Existing drawn nodes

`IDotMotionNodeFactory` is an optional connector service; `IDotMotionNode` exposes geometry, interaction, lifecycle and a local drawing callback on an existing canvas. Core has no DrawnUI dependency. The effect retains its renderer and resources; the connector owns only the post-effect attachment and scoped host subscriptions. Disposing a decoration never disposes the consumer canvas.
