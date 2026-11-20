using SkiaSharp;

namespace DotMotion;

// Valores iniciales compartidos por el wrapper MAUI y las propiedades adjuntas de MAUI y Uno.
internal static class LightDefaults
{
    public const double LineWidth = 1, LineOpacity = .55, LengthRatio = .47, Duration = 2.6;
    public const double InnerGlowSize = 16, InnerGlowOpacity = .55;
    public const double OuterGlowSize = 4, OuterGlowOpacity = .16;
    public const double PulseAmount = 0, PulseDuration = 4.8, GlowPadding = 8;
}

// Foto del estilo: se reconstruye al cambiar una propiedad, NO para cada cuadro.
// Colors se trata como inmutable; cambiar la paleta crea un arreglo nuevo para invalidar
// correctamente el gradiente que guarda ContinuousLightRenderer en su caché.
internal sealed record LightAppearance
{
    public double Radius { get; init; } = 24;
    public bool LineEnabled { get; init; } = true;
    public bool InnerGlowEnabled { get; init; } = true;
    public bool OuterGlowEnabled { get; init; } = true;
    public double LineWidth { get; init; } = LightDefaults.LineWidth;
    public double LineOpacity { get; init; } = LightDefaults.LineOpacity;
    public double LengthRatio { get; init; } = LightDefaults.LengthRatio;
    public double InnerGlowSize { get; init; } = LightDefaults.InnerGlowSize;
    public double InnerGlowOpacity { get; init; } = LightDefaults.InnerGlowOpacity;
    public double OuterGlowSize { get; init; } = LightDefaults.OuterGlowSize;
    public double OuterGlowOpacity { get; init; } = LightDefaults.OuterGlowOpacity;
    public double PulseAmount { get; init; } = LightDefaults.PulseAmount;
    public double PulseDuration { get; init; } = LightDefaults.PulseDuration;
    public double Padding { get; init; } = LightDefaults.GlowPadding;
    public SKColor[] Colors { get; init; } = PaletteCatalog.Find(BorderBeamPalette.Spectrum).Colors.Select(SKColor.Parse).ToArray();

    public bool HasVisibleLight => Colors.Length > 0 && LengthRatio > 0 &&
        (LineEnabled && LineWidth > 0 && LineOpacity > 0 || InnerGlowEnabled && InnerGlowSize > 0 && InnerGlowOpacity > 0 ||
         OuterGlowEnabled && OuterGlowSize > 0 && OuterGlowOpacity > 0);

    public LightStyle ToStyle() => new(
        (float)Radius,
        // Un ancho geométrico mínimo permite que el halo exterior exista sin línea visible.
        (float)Math.Max(LineWidth, .1),
        -1, // Largo proporcional al perímetro; no se fija un largo absoluto.
        (float)LengthRatio,
        (float)OuterGlowSize,
        (float)OuterGlowOpacity,
        (float)(InnerGlowEnabled ? InnerGlowSize : 0),
        (float)InnerGlowOpacity,
        (float)PulseAmount,
        (float)PulseDuration,
        (float)Padding,
        SKColors.Transparent, // Sin contorno decorativo fijo cuando la luz está apagada.
        Colors,
        false,
        true, // La activación global se desvanece mediante LightFrame.Opacity.
        OuterGlowEnabled,
        LineEnabled && LineWidth > 0,
        (float)LineOpacity);
}
