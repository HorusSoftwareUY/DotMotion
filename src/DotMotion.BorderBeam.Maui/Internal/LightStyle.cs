using SkiaSharp;

namespace DotMotion;

// Contrato interno de dibujo. No depende del antiguo proyecto Horus.Maui.BorderBeam.
// Las medidas están en unidades MAUI y el arreglo de colores es inmutable por cuadro.
internal readonly record struct LightStyle(
    float CornerRadius, float BorderWidth, float BeamLength, float BeamLengthRatio,
    float GlowSize, float GlowOpacity, float InnerGlowSize, float InnerGlowOpacity,
    float PulseAmount, float PulseDuration, float Inset, SKColor TrackColor,
    SKColor[] Colors, bool Reverse, bool IsActive, bool OuterGlowEnabled, bool LineEnabled, float LineOpacity);
