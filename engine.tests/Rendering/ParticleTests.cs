using Engine.Ecs;
using Engine.Rendering;

using OpenTK.Mathematics;

using Xunit;

namespace Engine.Tests.Rendering;

public sealed class ParticleTests
{
    private static readonly ParticleEffect Effect = new() { Colors = [Color4.White], Lifetime = 1f, Size = 1f };

    [Theory]
    [InlineData(0.01f)]
    [InlineData(0.3f)]
    public void EmittersCreateTheSameNumberAtAnyFrameRate(float deltaTime)
    {
        World world = new();
        world.AddResource(new Particles(100));
        world.Create().Add(new Transform()).Add(new ParticleEmitter(Effect, 5f));
        world.Create().Add(new Transform()).Add(new ParticleEmitter(Effect, 5f)).Add(new Hidden());

        for (float time = 0f; time < 6.05f; time += deltaTime)
        {
            ParticleSystem.Update(world, deltaTime);
        }

        Assert.InRange(world.GetResource<Particles>().Buffer.Total, 30, 31);
    }

    [Fact]
    public void NewParticlesReplaceTheOldest()
    {
        Particles particles = new(4);
        Particles copy = particles;
        copy.Burst(Effect, new Vector3(1f, 0f, 0f), 3);
        particles.Burst(Effect, new Vector3(2f, 0f, 0f), 3);

        Assert.Equal([2f, 2f, 1f, 2f], particles.Buffer.Ring.Select(p => p.Start.X));
    }
}