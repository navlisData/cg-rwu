using OpenTK.Mathematics;

namespace engine.Rendering;

public struct RenderSettings
{
    /// Window size at which scaled UI elements have their original size. Without it, the UI is not scaled.
    public Vector2? UiReferenceResolution;

    /// Only draws the UI.
    public bool HideWorld;
}
