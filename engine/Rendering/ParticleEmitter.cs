namespace Engine.Rendering;

/// <summary>
///     Continuously creates particles at the <see cref="Transform" /> of the entity.
/// </summary>
public struct ParticleEmitter(ParticleEffect effect, float particlesPerSecond)
{
    public ParticleEffect Effect = effect;
    public float ParticlesPerSecond = particlesPerSecond;

    /// Part of the next particle that is already due.
    internal float Pending;
}