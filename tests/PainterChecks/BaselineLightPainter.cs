using System.Diagnostics;
using SkiaSharp;
using DotMotion;

namespace DotMotion.PerformanceBaseline;

/// <summary>Pintor común: solo consume el estado preparado por BorderBeam.</summary>
internal sealed class BaselineLightPainter : IDisposable
{
    // Un campo continuo para línea e interior. No suma elipses ni une trozos de path.
    // La galería conserva BeamRenderer; este renderer pertenece a DotMotion.BorderBeam.Maui.
    readonly ContinuousLightRenderer _renderer = new();
    // Impide liberar el renderer mientras otro hilo lo utiliza.
    readonly object _gate = new();
    LightFrame _frame = new(0, 0, 1, new LightAppearance());
    bool _disposed;
    public DrawMeasurements Measurements { get; } = new();

    // La paleta y demás valores viajan juntos, sin mutar un cuadro que se está dibujando.
    public void SetFrame(LightFrame frame) => Volatile.Write(ref _frame, frame);

    public void Draw(SKCanvas canvas, double pixelWidth, double pixelHeight, double scale)
    {
        if (pixelWidth <= 0 || pixelHeight <= 0 || scale <= 0) return;
        long start = Stopwatch.GetTimestamp();
        lock (_gate)
        {
            if (_disposed) return;
            var frame = Volatile.Read(ref _frame);
            // Cada Save tiene su Restore; las transformaciones no afectan a otros dibujos.
            canvas.Save();
            canvas.Scale((float)scale);
            var size = new SKSize((float)(pixelWidth / scale), (float)(pixelHeight / scale));
            if (frame.Opacity > 0 && frame.Appearance.HasVisibleLight)
            {
                // Aplica el fade a todas las capas juntas; el contenido nativo sigue intacto.
                using var alpha = new SKPaint { Color = SKColors.White.WithAlpha((byte)(Math.Clamp(frame.Opacity, 0, 1) * 255)) };
                canvas.SaveLayer(new SKRect(0, 0, size.Width, size.Height), alpha);
                var style = frame.Appearance.ToStyle();
                // Interior, línea y exterior son independientes, pero siguen el MISMO tramo.
                // Skia ejecuta el campo sobre el anfitrión elegido, sin rasterizar
                // previamente el interior en una imagen CPU por cada cuadro.
                _renderer.DrawInnerGlow(canvas, size, style, (float)frame.Progress, frame.BreathSeconds);
                _renderer.DrawForeground(canvas, size, style, (float)frame.Progress, frame.BreathSeconds);
                canvas.Restore();
            }
            canvas.Restore();
        }
        // Duración transcurrida, incluida una posible espera del lock. No mide trabajo
        // finalizado en GPU ni presentación. Se conserva para diagnóstico del laboratorio.
        Measurements.Record(Stopwatch.GetElapsedTime(start).TotalMilliseconds);
    }
    public void Dispose()
    {
        lock (_gate) { _disposed = true; _renderer.Dispose(); }
    }
}

