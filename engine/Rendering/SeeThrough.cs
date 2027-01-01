using Engine.Ecs;

namespace engine.Rendering;

/// <summary>
///     Reveals an entity behind obstacles by dissolving them in a circle around it.
/// </summary>
public struct SeeThrough
{
    public Entity Target;

    public float Radius;

    /// Size of the dither pattern. Should match the art.
    public float PixelsPerUnit;
}
