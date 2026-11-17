// El aspecto se configura desde las propiedades de BorderBeam.cs, también desde XAML.
// Paletas predefinidas: PaletteCatalog.cs. Traducción al dibujo: LightAppearance.cs.
// Las cuatro rutas utilizan este mismo pintor y el mismo estilo.
using SkiaSharp.Views.Maui.Controls;

namespace DotMotion.Rendering;

/// <summary>
/// Adapta vistas de SkiaSharp directo al contrato IDotMotionSurface.
/// En iOS la variante GPU del laboratorio utiliza otra clase, MetalLightSurface,
/// para usar Metal; BorderBeam.cs selecciona esa clase en lugar de este SKGLView.
/// </summary>
internal sealed class SkiaDrawingSurface : IDotMotionSurface
{
    // Solo se crea una de estas dos vistas. El signo ? permite que la otra quede en null.
    readonly SKCanvasView? _cpu;
    readonly SKGLView? _gpu;

    // Recibe el pintor de este BorderBeam; no crea un dibujo distinto para CPU y GPU.
    readonly IDotMotionDrawing _painter;
    readonly SurfaceTelemetry _telemetry = new("SkiaSharp");

    // Densidad física de pantalla. 1 es un respaldo hasta que la vista se carga.
    double _density = 1;

    /// <param name="accelerated">true selecciona SKGLView; false selecciona SKCanvasView.</param>
    /// <param name="painter">Pintor común que contiene el estilo, el estado y las mediciones.</param>
    public SkiaDrawingSurface(bool accelerated, IDotMotionDrawing painter)
    {
        _painter = painter;

        if (accelerated)
        {
            _gpu = new SKGLView
            {
                InputTransparent = true,   // Los toques pasan al contenido MAUI que está debajo.
                HasRenderLoop = false,     // No crea un bucle continuo propio: BorderBeam pide cuadros.
                EnableTouchEvents = false  // La superficie decorativa no necesita eventos táctiles.
            };

            // += conecta el evento de dibujo con el método que prepara y pinta la superficie GPU.
            _gpu.PaintSurface += GpuPaint;
            View = _gpu;
        }
        else
        {
            _cpu = new SKCanvasView
            {
                InputTransparent = true,  // Preserva la interacción con Entry, Button u otro hijo.
                EnableTouchEvents = false // Skia no procesa toques para este efecto decorativo.
            };

            // La vista CPU avisa cuándo su lienzo está disponible para dibujar.
            _cpu.PaintSurface += CpuPaint;
            View = _cpu;
        }

        // Loaded ocurre cuando la vista se conecta a la interfaz nativa.
        View.Loaded += Loaded;
    }

    // Expone la vista elegida para que BorderBeam la agregue a su layout.
    public View View { get; }
    public SurfaceSnapshot Snapshot() => _telemetry.Snapshot();

    // Captura la densidad de pantalla al cargar y solicita el primer dibujo.
    // s es el emisor del evento; e contiene sus datos. Aquí no necesitamos utilizarlos.
    void Loaded(object? s, EventArgs e)
    {
        _density = DeviceDisplay.Current.MainDisplayInfo.Density;
        RequestFrame();
    }

    // Callback que entrega SKCanvasView con una superficie raster lista para pintar.
    void CpuPaint(object? s, SkiaSharp.Views.Maui.SKPaintSurfaceEventArgs e)
    {
        // Borra el cuadro anterior con transparencia para evitar estelas y fondos opacos.
        // No borra la card nativa: solamente el lienzo de esta capa decorativa.
        e.Surface.Canvas.Clear(SKColors.Transparent);

        // Info trae dimensiones físicas. Width de la vista está en unidades MAUI.
        // Su cociente permite ajustar la escala al tamaño real de la superficie.
        // Si la vista todavía no tiene ancho, se usa la densidad como respaldo.
        double scale = View.Width > 0 ? e.Info.Width / View.Width : _density;
        _painter.Draw(e.Surface.Canvas, e.Info.Width, e.Info.Height, scale);
        _telemetry.Record(e.Surface, e.Info.Width, e.Info.Height, scale);
    }

    // Callback de SKGLView con una superficie respaldada por GPU.
    void GpuPaint(object? s, SkiaSharp.Views.Maui.SKPaintGLSurfaceEventArgs e)
    {
        // También limpia antes de pintar: un fondo opaco taparía el contenido existente.
        e.Surface.Canvas.Clear(SKColors.Transparent);

        // BackendRenderTarget describe el destino GPU y su tamaño físico en píxeles.
        // El pintor aplica _density para conservar los mismos tamaños visuales que en CPU.
        double scale = View.Width > 0 ? e.BackendRenderTarget.Width / View.Width : _density;
        _painter.Draw(e.Surface.Canvas, e.BackendRenderTarget.Width, e.BackendRenderTarget.Height, scale);
        _telemetry.Record(e.Surface, e.BackendRenderTarget.Width, e.BackendRenderTarget.Height, scale);
    }

    // InvalidateSurface pide repintar a la vista creada. ?. omite la llamada si es null.
    // BorderBeam decide cuándo hacerlo, cuándo pausar y cuándo dejar de pedir cuadros.
    public void RequestFrame()
    {
        _cpu?.InvalidateSurface();
        _gpu?.InvalidateSurface();
    }

    // Desconecta los eventos para que esta superficie deje de llamar al pintor al retirarse.
    // El pintor se libera por separado en BorderBeam.cs; su propietario administra su vida útil.
    public void Dispose()
    {
        View.Loaded -= Loaded;
        if (_cpu is not null) _cpu.PaintSurface -= CpuPaint;
        if (_gpu is not null) _gpu.PaintSurface -= GpuPaint;

        // Handler es el adaptador entre la View de MAUI y la vista de iOS/Android.
        View.Handler?.DisconnectHandler();
    }
}

