using Engine.Ecs;
using Engine.Ecs.Querying;

namespace Engine.Rendering;

/// <summary>
///     Moves time forward for all <see cref="Particles" /> and lets every <see cref="ParticleEmitter" /> create new
///     ones. Requires the <see cref="Particles" /> resource.
/// </summary>
internal static class ParticleSystem
{
    private static readonly Query EmitterQuery = new QueryBuilder()
        .With<ParticleEmitter>()
        .With<Transform>()
        .Without<Hidden>()
        .Build();

    /// <param name="world">World that contains the particles.</param>
    /// <param name="deltaTime">Time in seconds since the last call. Without calls, all particles stand still.</param>
    public static void Update(WorldView world, float deltaTime)
    {
        Particles particles = world.GetResource<Particles>();

        foreach (Entity e in EmitterQuery.AsEnumerator(world))
        {
            ref ParticleEmitter emitter = ref world.Get<ParticleEmitter>(e);
            emitter.Pending += emitter.ParticlesPerSecond * deltaTime;

            int count = (int)emitter.Pending;
            emitter.Pending -= count;
            particles.Burst(emitter.Effect, world.Get<Transform>(e).Position, count);
        }

        // Comes last, so that all particles of a frame have the same age, no matter which system created them.
        particles.Buffer.Advance(deltaTime);
    }
}