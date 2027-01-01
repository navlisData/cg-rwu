using OpenTK.Mathematics;

namespace Engine.Rendering;

/// <summary>
///     Describes what particles look like and how they move. Each particle varies randomly within the given ranges.
/// </summary>
public sealed class ParticleEffect
{
    /// Every particle gets one of these colors. Alpha only counts for flat particles, others are always opaque.
    public required Color4[] Colors { get; init; }

    /// Whether the particles lie on the ground and fade away instead of standing upright and shrinking.
    public bool IsFlat { get; init; }

    /// Start of the particles, relative to where the effect is used.
    public Vector3 Offset { get; init; }

    /// Largest distance between a particle's start and <see cref="Offset" />, per axis.
    public Vector3 OffsetRange { get; init; }

    public Vector3 Velocity { get; init; }

    /// Largest difference to <see cref="Velocity" />, per axis.
    public Vector3 VelocityRange { get; init; }

    /// Downwards acceleration, negative values pull upwards. Falling particles stay where they land.
    public float Gravity { get; init; }

    /// Longest time in seconds that particles exist. The shortest is half of it.
    public required float Lifetime { get; init; }

    public required float Size { get; init; }
}