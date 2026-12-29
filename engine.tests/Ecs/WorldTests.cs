using Engine.Ecs;

using Xunit;

namespace Engine.Tests.Ecs;

public sealed class WorldTests
{
    [Fact]
    public void DefaultEntityIsNeverAlive()
    {
        World world = new();
        Entity first = world.CreateEntity();

        Assert.True(world.IsAlive(first));
        Assert.False(world.IsAlive(default));
        Assert.Throws<InvalidOperationException>(() => world.Has<A>(default));
    }

    [Fact]
    public void DestroyedEntityStaysInvalidAfterItsIdIsReused()
    {
        World world = new();
        Entity old = world.CreateEntity();
        world.Add(old, new A(1));
        world.DestroyEntity(old);
        Entity reused = world.CreateEntity();

        Assert.Equal(old.Id, reused.Id);
        Assert.True(old != reused);
        Assert.False(world.IsAlive(old));
        Assert.Throws<InvalidOperationException>(() => world.DestroyEntity(old));
        Assert.False(world.Has<A>(reused));
    }

    [Fact]
    public void GetThrowsIfTheComponentIsMissing()
    {
        World world = new();
        Entity e = world.CreateEntity();

        Assert.Throws<InvalidOperationException>(() => world.Get<A>(e));
    }

    [Fact]
    public void EnsureKeepsAnExistingValue()
    {
        World world = new();
        Entity e = world.CreateEntity();

        Assert.Equal(1, world.Ensure(e, new A(1)).Value);
        Assert.Equal(1, world.Ensure(e, new A(2)).Value);
    }
}