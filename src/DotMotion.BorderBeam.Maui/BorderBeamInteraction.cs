namespace DotMotion;

/// <summary>Optional interaction presets. Native commands and text editing remain on the content.</summary>
public enum BorderBeamInteraction
{
    /// <summary>Only draws light; does not attach interaction handlers.</summary>
    None,
    /// <summary>Observes the native button's press and release, preserving its command.</summary>
    Button,
    /// <summary>Provides press feedback for a card with a BorderBeam.Command.</summary>
    Card,
    /// <summary>Observes the first supported input and emphasizes its outline while editing or its selector is open.</summary>
    Input,
}
