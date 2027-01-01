using OpenTK.Mathematics;

namespace Engine.Rendering;

/// <summary>
///     Holds the particles of a world.
/// </summary>
/// <param name="capacity">New particles replace the oldest ones if there are more than this.</param>
public readonly struct Particles(int capacity)
{
    /// A class, so that copies of the resource share their particles.
    internal readonly ParticleBuffer Buffer = new(capacity);

    /// <summary>
    ///     Creates particles that don't belong to an entity, for example when something is destroyed.
    /// </summary>
    /// <param name="effect">Look and movement of the particles.</param>
    /// <param name="position">Point on the ground below the effect. Falling particles land at its height.</param>
    /// <param name="count">Number of particles.</param>
    public void Burst(ParticleEffect effect, Vector3 position, int count)
    {
        this.Buffer.Burst(effect, position, count);
    }
}