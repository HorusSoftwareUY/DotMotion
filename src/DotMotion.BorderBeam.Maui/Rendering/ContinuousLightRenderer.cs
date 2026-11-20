using SkiaSharp;

namespace DotMotion;

/// <summary>
/// Dibuja un solo campo de luz. Cada píxel calcula su distancia al mismo borde
/// redondeado: no hay uniones entre trozos de línea ni elipses superpuestas.
/// Pertenece a DotMotion; la galería conserva su renderer anterior.
/// </summary>
internal sealed class ContinuousLightRenderer : IDisposable
{
    // El programa se compila una vez por renderer. Skia lo ejecuta en la superficie
    // actual, tanto raster/CPU como GPU, sin crear imágenes del interior por cuadro.
    const string Source = """
        uniform float4 bounds;
        uniform float radius;
        uniform float borderWidth;
        uniform float beamRatio;
        uniform float progress;
        uniform float reverse;
        uniform float pixelSize;
        uniform float innerDepth;
        uniform float innerStrength;
        uniform float outerSize;
        uniform float outerStrength;
        uniform float lineOpacity;
        uniform float layer;
        uniform shader palette;

        const float PI = 3.141592653589793;

        // Proyecta radialmente sobre el perímetro. También en el interior, el color
        // cambia de forma continua: no cambia bruscamente al elegir otra arista cercana.
        float perimeterPosition(float2 p, float2 halfSize, float r) {
            float2 straight = max(halfSize - r, float2(0));
            float2 v = max(abs(p), float2(0.00001));
            float scale = min(halfSize.x / v.x, halfSize.y / v.y);
            float2 hit = v * scale;
            if (r > 0.0001 && hit.x > straight.x && hit.y > straight.y) {
                float vv = dot(v, v);
                float vb = dot(v, straight);
                float disc = max(vb * vb - vv * (dot(straight, straight) - r * r), 0.0);
                hit = v * ((vb + sqrt(disc)) / vv);
            }
            float2 q = hit - straight;
            float h = 2.0 * straight.x;
            float vLength = 2.0 * straight.y;
            float arc = PI * r * 0.5;
            float2 signedHit = hit * float2(p.x < 0 ? -1 : 1, p.y < 0 ? -1 : 1);
            if (r > 0.0001 && q.x > 0.00001 && q.y > 0.00001) {
                if (p.x >= 0 && p.y < 0) return h + r * atan(q.x, q.y);
                if (p.x >= 0 && p.y >= 0) return h + arc + vLength + r * atan(q.y, q.x);
                if (p.x < 0 && p.y >= 0) return 2.0 * h + 2.0 * arc + vLength + r * atan(q.x, q.y);
                return 2.0 * h + 3.0 * arc + 2.0 * vLength + r * atan(q.y, q.x);
            }
            if (q.y >= q.x) {
                if (p.y < 0) return signedHit.x + straight.x;
                return h + 2.0 * arc + vLength + straight.x - signedHit.x;
            }
            if (p.x >= 0) return h + arc + signedHit.y + straight.y;
            return 2.0 * h + 3.0 * arc + vLength + straight.y - signedHit.y;
        }

        half4 beamAt(float s) {
            if (reverse > 0.5) s = -s;
            float delta = fract(s - progress + 0.5) - 0.5;
            float t = delta / beamRatio + 0.5;
            float envelope = 1.0;
            if (beamRatio < 1.0) envelope = smoothstep(0.0, 0.18, min(t, 1.0 - t));
            if (envelope <= 0.0) return half4(0);
            return palette.eval(float2(clamp(t, 0.0, 1.0), 0)) * half(envelope);
        }

        // A projected point is already on the boundary. The along-edge component
        // determines its distance from the midpoint, including the rounded arc.
        float alongEdge(float coordinate, float straight, float r) {
            float magnitude = abs(coordinate);
            if (magnitude <= straight || r <= 0.0001) return coordinate;
            float angle = asin(clamp((magnitude - straight) / r, 0.0, 1.0));
            return sign(coordinate) * (straight + r * angle);
        }

        half4 projectedInner(float2 p, float2 halfSize, float r, float perimeter) {
            float2 straight = halfSize - r;
            float2 corner = max(abs(p) - straight, float2(0));
            float2 reach = straight + sqrt(max(r*r - corner.yx*corner.yx, float2(0)));
            float4 gaps = float4(reach.x - p.x, reach.x + p.x, reach.y - p.y, reach.y + p.y);
            float closest = min(min(gaps.x, gaps.y), min(gaps.z, gaps.w));
            float band = min(20.0, max(4.0, innerDepth * 0.42));
            float4 weights = 1.0 - smoothstep(float4(0), float4(band), gaps - closest);
            float h = 2.0 * straight.x;
            float v = 2.0 * straight.y;
            float arc = PI * r * 0.5;
            half4 result = half4(0);
            if (weights.x > 0.0 || weights.y > 0.0) {
                float offset = alongEdge(p.y, straight.y, r);
                if (weights.x > 0.0) result += beamAt((h + arc + straight.y + offset) / perimeter) * half(weights.x);
                if (weights.y > 0.0) result += beamAt((2.0*h + 3.0*arc + v + straight.y - offset) / perimeter) * half(weights.y);
            }
            if (weights.z > 0.0 || weights.w > 0.0) {
                float offset = alongEdge(p.x, straight.x, r);
                if (weights.z > 0.0) result += beamAt((h + 2.0*arc + v + straight.x - offset) / perimeter) * half(weights.z);
                if (weights.w > 0.0) result += beamAt((straight.x + offset) / perimeter) * half(weights.w);
            }
            return result / half(dot(weights, float4(1)));
        }

        half4 main(float2 coord) {
            float2 halfSize = (bounds.zw - bounds.xy) * 0.5;
            float2 p = coord - (bounds.xy + bounds.zw) * 0.5;
            float2 q = abs(p) - halfSize + radius;
            // Distancia firmada exacta: negativa dentro, positiva fuera.
            float distance = length(max(q, float2(0))) + min(max(q.x, q.y), 0.0) - radius;
            float alpha;
            if (layer < 0.5) {
                // Un único valor de opacidad por píxel; nunca se suman fuentes vecinas.
                float inside = 1.0 - smoothstep(-pixelSize * 0.5, pixelSize * 0.5, distance);
                float falloff = max(1.0 - max(-distance, 0.0) / max(innerDepth, 0.0001), 0.0);
                alpha = innerStrength * falloff * falloff * inside;
            } else {
                float line = lineOpacity * (1.0 - smoothstep(
                    borderWidth * 0.5 - pixelSize * 0.5,
                    borderWidth * 0.5 + pixelSize * 0.5,
                    abs(distance + borderWidth * 0.5)));
                float outside = smoothstep(-pixelSize * 0.5, pixelSize * 0.5, distance);
                float normalized = max(distance, 0.0) / max(outerSize * 0.5, 0.0001);
                float halo = outerStrength * exp(-0.5 * normalized * normalized) * outside;
                if (normalized > 3.0) halo = 0.0;
                alpha = line + halo * (1.0 - line);
            }
            // Evita calcular ángulos y colores donde no hay luz, también en CPU.
            if (alpha <= 0.0001) return half4(0);
            float perimeter = 4.0 * (halfSize.x + halfSize.y - 2.0 * radius) + 2.0 * PI * radius;
            float depth = max(-distance, 0.0);
            if (layer < 0.5 && depth >= 8.0)
                return projectedInner(p, halfSize, radius, perimeter) * half(alpha);
            float s = perimeterPosition(p, halfSize, radius) / perimeter;
            if (layer < 0.5 && depth > 0.0) {
                float mixAmount = smoothstep(0.0, 8.0, depth);
                half4 projected = projectedInner(p, halfSize, radius, perimeter);
                return mix(beamAt(s), projected, half(mixAmount)) * half(alpha);
            }
            // Keep the shipped line, outer glow and edge arithmetic.
            if (reverse > 0.5) s = -s;
            float delta = fract(s - progress + 0.5) - 0.5;
            float t = delta / beamRatio + 0.5;
            float envelope = 1.0;
            if (beamRatio < 1.0) envelope = smoothstep(0.0, 0.18, min(t, 1.0 - t));
            if (envelope <= 0.0) return half4(0);
            return palette.eval(float2(clamp(t, 0.0, 1.0), 0)) * half(alpha * envelope);
        }
        """;

    readonly SKRuntimeEffect _effect;
    readonly SKRuntimeEffectUniforms _uniforms;
    readonly SKRuntimeEffectChildren _children;
    readonly SKPaint _paint = new() { IsAntialias = true, BlendMode = SKBlendMode.SrcOver };
    readonly SKPaint _trackPaint = new() { IsAntialias = true, Style = SKPaintStyle.Stroke };
    SKColor[]? _colors;
    SKShader? _palette;
    bool _paletteClosed;

    public ContinuousLightRenderer()
    {
        _effect = SKRuntimeEffect.CreateShader(Source, out var error)
            ?? throw new InvalidOperationException($"Unable to compile Edge Light: {error}");
        _uniforms = new SKRuntimeEffectUniforms(_effect);
        _children = new SKRuntimeEffectChildren(_effect);
    }

    public void DrawInnerGlow(SKCanvas canvas, SKSize size, in LightStyle style, float progress, double seconds)
    {
        if (style.InnerGlowSize <= 0 || style.InnerGlowOpacity <= 0) return;
        Draw(canvas, size, style, progress, seconds, true);
    }

    public void DrawForeground(SKCanvas canvas, SKSize size, in LightStyle style, float progress, double seconds)
    {
        if (style.TrackColor.Alpha > 0 && style.BorderWidth > 0)
        {
            var rect = ContentRect(size, style.Inset);
            rect.Inflate(-style.BorderWidth / 2, -style.BorderWidth / 2);
            float r = Math.Max(0, style.CornerRadius - style.BorderWidth / 2);
            _trackPaint.Color = style.TrackColor;
            _trackPaint.StrokeWidth = style.BorderWidth;
            canvas.DrawRoundRect(rect, r, r, _trackPaint);
        }
        if ((!style.LineEnabled || style.LineOpacity <= 0) && !style.OuterGlowEnabled) return;
        Draw(canvas, size, style, progress, seconds, false);
    }

    void Draw(SKCanvas canvas, SKSize size, in LightStyle style, float progress, double seconds, bool inner)
    {
        if (!style.IsActive || style.Colors.Length == 0) return;
        var rect = ContentRect(size, style.Inset);
        if (rect.Width <= 0 || rect.Height <= 0) return;
        float radius = Math.Clamp(style.CornerRadius, 0, Math.Min(rect.Width, rect.Height) / 2);
        float perimeter = 2 * (rect.Width + rect.Height - 4 * radius) + MathF.Tau * radius;
        float ratio = Math.Clamp(style.BeamLength < 0 ? style.BeamLengthRatio : style.BeamLength / perimeter, 0, 1f);
        if (ratio <= 0) return;

        EnsurePalette(style.Colors, ratio >= 1f);
        var breath = ResolveBreath(style, seconds);
        _uniforms["bounds"] = new[] { rect.Left, rect.Top, rect.Right, rect.Bottom };
        _uniforms["radius"] = radius;
        _uniforms["borderWidth"] = Math.Max(0, style.BorderWidth);
        _uniforms["beamRatio"] = ratio;
        _uniforms["progress"] = progress;
        _uniforms["reverse"] = style.Reverse ? 1f : 0f;
        var matrix = canvas.TotalMatrix;
        // Un píxel físico de transición; la línea no depende de fragmentos de paths.
        _uniforms["pixelSize"] = 1f / Math.Max(.01f, MathF.Sqrt(matrix.ScaleX * matrix.ScaleX + matrix.SkewY * matrix.SkewY));
        _uniforms["innerDepth"] = breath.Depth;
        _uniforms["innerStrength"] = breath.InnerOpacity;
        _uniforms["outerSize"] = Math.Max(0, style.GlowSize);
        _uniforms["outerStrength"] = style.OuterGlowEnabled && style.GlowSize > 0 ? breath.OuterOpacity : 0f;
        _uniforms["lineOpacity"] = style.LineEnabled && style.BorderWidth > 0 ? style.LineOpacity : 0f;
        _uniforms["layer"] = inner ? 0f : 1f;
        using var shader = _effect.ToShader(_uniforms, _children);
        _paint.Shader = shader;
        canvas.DrawRect(new SKRect(0, 0, size.Width, size.Height), _paint);
        _paint.Shader = null;
    }

    // Conserva exactamente los límites y la fase de respiración de la API anterior.
    // PulseAmount A, tamaño S, opacidad O:
    // profundidad: S*(1-A/2) .. S*(1+A/2); opacidad: O*(1-A) .. O.
    // La línea no respira. PulseDuration cambia el tiempo, no estos límites.
    internal static (float Depth, float InnerOpacity, float OuterOpacity) ResolveBreath(in LightStyle style, double seconds)
    {
        float amount = Math.Clamp(style.PulseAmount, 0, 1);
        float wave = (float)(.5 + .5 * Math.Sin(seconds * Math.Tau / Math.Max(.1f, style.PulseDuration)));
        float strength = 1 - amount + amount * wave;
        return (style.InnerGlowSize * (1 - amount * .5f + amount * wave),
            style.InnerGlowOpacity * strength, style.GlowOpacity * strength);
    }

    void EnsurePalette(SKColor[] colors, bool closed)
    {
        if (ReferenceEquals(colors, _colors) && closed == _paletteClosed) return;
        // Cierra también la transición cromática. No modifica el arreglo del consumidor.
        // Si ya termina en el color inicial, respeta ese ciclo sin duplicar el stop.
        SKColor[] stops = closed && colors.Length > 1 && colors[^1] != colors[0]
            ? [.. colors, colors[0]] : colors;
        var next = stops.Length == 1 ? SKShader.CreateColor(stops[0]) :
            SKShader.CreateLinearGradient(new SKPoint(0, 0), new SKPoint(1, 0), stops, null, SKShaderTileMode.Clamp);
        _children["palette"] = next;
        _palette?.Dispose();
        _palette = next;
        _colors = colors;
        _paletteClosed = closed;
    }

    static SKRect ContentRect(SKSize size, float inset) => new(inset, inset, size.Width - inset, size.Height - inset);

    public void Dispose()
    {
        _paint.Dispose();
        _trackPaint.Dispose();
        _children.Dispose();
        _uniforms.Dispose();
        _palette?.Dispose();
        _effect.Dispose();
    }
}
