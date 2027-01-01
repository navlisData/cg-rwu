using OpenTK.Mathematics;

namespace engine.Rendering;

/// <summary>
///     Makes all solid sprites cast shadows. Without this resource there are none.
/// </summary>
public struct Sun
{
    /// Where the shadow of a point ends up on the ground, per unit of its height.
    public Vector2 ShadowDirection;

    /// How much darker shaded areas are, from 0 to 1.
    public float Strength;

    /// Resolution of the shadows. Looks best if it matches the art.
    public float PixelsPerUnit;
}
