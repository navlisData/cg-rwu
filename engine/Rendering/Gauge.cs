using OpenTK.Mathematics;

namespace engine.Rendering;

/// <summary>
///     Shows a bar above an entity, such as its health.
/// </summary>
public struct Gauge
{
    /// Filled part of the bar, from 0 to 1.
    public float Fill;

    public Color4 Color;
}
