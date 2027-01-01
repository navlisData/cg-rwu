using Engine.Ecs;
using Engine.Ecs.Querying;
using Engine.Ecs.Systems;

using Xunit;

namespace Engine.Tests.Ecs;

public sealed class CommandsTests
{
    private readonly World world = new();

    public CommandsTests()
    {
        this.world.AddState(DayOfWeek.Monday);
    }

    [Fact]
    public void ChangesAreAppliedLaterAndInOrder()
    {
        Entity e = this.world.Create().Add(new A(1)).ToEntity();
        this.world.Commands.On(e).Remove<A>().Add(new A(2)).Add(new A(3)).Add(new B(4)).Remove<B>();

        Assert.Equal(1, this.world.Get<A>(e).Value);

        this.world.Commands.Apply();

        Assert.Equal(3, this.world.Get<A>(e).Value);
        Assert.False(this.world.Has<B>(e));
    }

    [Fact]
    public void CreatedEntityIsNotAliveBeforeApply()
    {
        Entity e = this.world.Commands.Create().Add(new A(1)).ToEntity();
        this.world.Commands.On(e).Add(new B(2));
        Entity other = this.world.CreateEntity();

        Assert.False(this.world.IsAlive(e));
        Assert.Throws<InvalidOperationException>(() => this.world.Has<A>(e));
        Assert.NotEqual(e.Id, other.Id);

        this.world.Commands.Apply();

        Assert.True(this.world.IsAlive(e));
        Assert.Equal((1, 2), (this.world.Get<A>(e).Value, this.world.Get<B>(e).Value));
    }

    [Fact]
    public void EntityCanBeCreatedAndDestroyedAtOnce()
    {
        Entity e = this.world.Commands.Create().Add(new A(1)).ToEntity();
        this.world.Commands.On(e).Destroy();
        this.world.Commands.Apply();

        Assert.False(this.world.IsAlive(e));
        Assert.Throws<InvalidOperationException>(() => this.world.Commands.On(e));
        Assert.Empty(QueryTests.Run(this.world, new QueryBuilder().With<A>().Build()));
    }

    [Fact]
    public void ReferencesStayValidWhileChangesAreQueued()
    {
        Entity e = this.world.Create().Add(new A(1)).ToEntity();
        ref A a = ref this.world.Get<A>(e);

        // Enough to make the storage grow, which moves all components.
        for (int i = 0; i < 1000; i++)
        {
            this.world.Commands.Create().Add(new A());
        }

        a.Value = 2;
        this.world.Commands.Apply();

        Assert.Equal(2, this.world.Get<A>(e).Value);
    }

    [Fact]
    public void ChangesToDestroyedEntitiesAreSkipped()
    {
        Entity destroyed = this.world.CreateEntity();
        Entity other = this.world.CreateEntity();

        this.world.Commands.On(destroyed).Destroy();
        this.world.Commands.On(destroyed).Add(new A(1)).Remove<B>().Destroy();
        this.world.Commands.On(other).Add(new A(2));
        this.world.Commands.Apply();

        Assert.False(this.world.IsAlive(destroyed));
        Assert.Equal(2, this.world.Get<A>(other).Value);
        Assert.Throws<InvalidOperationException>(() => this.world.Commands.On(destroyed));
    }

    [Fact]
    public void ChangesStayInSyncWhenASystemThrows()
    {
        Entity first = this.world.CreateEntity();
        Entity second = this.world.CreateEntity();
        SystemScheduler<DayOfWeek> failing = new SystemScheduler<DayOfWeek>().Add(w =>
        {
            w.Commands.On(first).Add(new A(1));
            throw new InvalidOperationException();
        });
        SystemScheduler<DayOfWeek> working = new SystemScheduler<DayOfWeek>()
            .Add(w => w.Commands.On(second).Add(new A(2)));

        Assert.Throws<InvalidOperationException>(() => failing.Run(this.world));
        working.Run(this.world);

        Assert.Equal((1, 2), (this.world.Get<A>(first).Value, this.world.Get<A>(second).Value));
    }

    [Fact]
    public void SchedulerAppliesChangesAfterEachSystem()
    {
        Query query = new QueryBuilder().With<A>().Build();
        List<int> counts = [];

        new SystemScheduler<DayOfWeek>()
            .Add(w =>
            {
                w.Commands.Create().Add(new A());
                counts.Add(QueryTests.Run(w, query).Count);
            })
            .Add(w => counts.Add(QueryTests.Run(w, query).Count))
            .Run(this.world);

        Assert.Equal([0, 1], counts);
    }
}