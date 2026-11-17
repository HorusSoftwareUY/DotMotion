# Painter regression check

Run from the solution root with the .NET 10 SDK:

```sh
dotnet run --project tests/PainterChecks/PainterChecks.csproj -c Release
```

This macOS check compares the production painter with the preserved preview.4 painter
on transparent raster canvases. It covers 384 combinations of density, span, palette
alpha, visible layers and fade opacity, and checks canvas state and resource disposal.
It does not measure displayed FPS or certify pixel equality on a physical Metal surface.
