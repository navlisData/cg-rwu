using OpenTK.Mathematics;

namespace engine.Rendering;

/// <summary>
///     Places an entity on the screen instead of in the world.
/// </summary>
public struct UiTransform
{
    public UiAnchor Anchor;

    /// Distance from the anchor in pixels, Y points down.
    public Vector2 Offset;

    /// Size in pixels.
    public Vector2 Size;

    /// How offset and size adapt to the size of the window.
    public UiScaleMode ScaleMode;
}
