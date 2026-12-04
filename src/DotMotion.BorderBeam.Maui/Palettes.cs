namespace DotMotion;

// Nombres públicos que pueden utilizarse directamente en XAML: Palette="Ocean".
/// <summary>Paletas predefinidas para un único gradiente continuo.</summary>
public enum BorderBeamPalette
{
    /// <summary>Paleta Spectrum con los seis colores de la identidad DotMotion.</summary>
    Spectrum,
    /// <summary>Paleta Aurora.</summary>
    Aurora,
    /// <summary>Paleta Ocean.</summary>
    Ocean,
    /// <summary>Paleta Sunset.</summary>
    Sunset,
    /// <summary>Paleta Ember.</summary>
    Ember,
    /// <summary>Paleta Rose.</summary>
    Rose,
    /// <summary>Paleta Meadow.</summary>
    Meadow,
    /// <summary>Paleta Pastel.</summary>
    Pastel,
    /// <summary>Paleta Moonlight.</summary>
    Moonlight,
    /// <summary>Paleta Graphite.</summary>
    Graphite,
}

internal sealed record PaletteDefinition(BorderBeamPalette Key, string Name, IReadOnlyList<string> Colors);

// Solo datos: no crea vistas ni recursos gráficos. Cada paleta describe UN gradiente continuo.
internal static class PaletteCatalog
{
    static PaletteDefinition Make(BorderBeamPalette key, params string[] colors) => new(key, key.ToString(), Array.AsReadOnly(colors));
    public static IReadOnlyList<PaletteDefinition> All { get; } = Array.AsReadOnly(new[]
    {
        Make(BorderBeamPalette.Spectrum, "#47D4ED", "#4E8AE1", "#9E72F4", "#E468B0", "#F48783", "#E9BC76"),
        Make(BorderBeamPalette.Aurora, "#5EF5BB", "#25D5D9", "#6C8CFF", "#BC72F7"),
        Make(BorderBeamPalette.Ocean, "#8DF4E8", "#31C6ED", "#3F88F7", "#5955CE"),
        Make(BorderBeamPalette.Sunset, "#FFCF81", "#FF925E", "#F5658D", "#AB6CEB"),
        Make(BorderBeamPalette.Ember, "#FFE6A6", "#FFB149", "#FF6B35", "#CF3B45"),
        Make(BorderBeamPalette.Rose, "#FFD0E6", "#F18CBE", "#D65DC4", "#9269DF"),
        Make(BorderBeamPalette.Meadow, "#D5F3A0", "#89DCA6", "#42C6AB", "#37A5A2"),
        Make(BorderBeamPalette.Pastel, "#FFD6C5", "#F4C1DD", "#C7BBF3", "#B5DAFA", "#C5F1DF"),
        Make(BorderBeamPalette.Moonlight, "#EFF4FF", "#C5D6F5", "#9EBDE3", "#B6ACDC"),
        Make(BorderBeamPalette.Graphite, "#DFE6EC", "#ACBBC9", "#7A91A9", "#A9B3C4"),
    });
    public static PaletteDefinition Find(BorderBeamPalette key) => All.FirstOrDefault(x => x.Key == key) ?? All[0];
}
