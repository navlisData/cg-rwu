using Engine.Ecs;
using Engine.Ecs.Querying;

using Xunit;

namespace Engine.Tests.Ecs;

public sealed class QueryTests
{
    private static readonly Query All = new QueryBuilder().With<A>().Build();

    [Fact]
    public void FiltersByComponents()
    {
        World world = new();
        Entity a = world.Create().Add(new A()).ToEntity();
        Entity ab = world.Create().Add(new A()).Add(new B()).ToEntity();
        Entity ac = world.Create().Add(new A()).Add(new C()).ToEntity();
        world.Create().Add(new B());

        Assert.Equal([a, ab, ac], Run(world, All));
        Assert.Equal([ab], Run(world, new QueryBuilder().With<A>().With<B>().Build()));
        Assert.Equal([a, ac], Run(world, new QueryBuilder().With<A>().Without<B>().Build()));
        Assert.Equal([ab, ac], Run(world, new QueryBuilder().With<A>().WithAny<B, C>().Build()));
        Assert.Empty(Run(world, new QueryBuilder().With<A>().With<NeverAdded>().Build()));
        Assert.Equal([a, ab, ac], Run(world, new QueryBuilder().With<A>().Without<NeverAdded>().Build()));
    }

    [Fact]
    public void TrySingleNeedsExactlyOneMatch()
    {
        World world = new();
        Assert.False(All.TrySingle(world, out _));

        Entity only = world.Create().Add(new A()).ToEntity();
        Assert.True(All.TrySingle(world, out Entity found));
        Assert.Equal(only, found);

        world.Create().Add(new A());
        Assert.False(All.TrySingle(world, out _));
        Assert.Throws<InvalidOperationException>(() => All.Single(world));
    }

    [Fact]
    public void DestroyingTheCurrentEntitySkipsNoOthers()
    {
        World world = new();
        for (int i = 0; i < 10; i++)
        {
            world.Create().Add(new A(i));
        }

        List<int> visited = [];
        foreach (Entity e in All.AsEnumerator(world))
        {
            visited.Add(world.Get<A>(e).Value);
            world.DestroyEntity(e);
        }

        Assert.Equal(Enumerable.Range(0, 10), visited.Order());
        Assert.Empty(Run(world, All));
    }

    internal static List<Entity> Run(WorldView world, Query query)
    {
        List<Entity> result = [];
        foreach (Entity e in query.AsEnumerator(world))
        {
            result.Add(e);
        }

        return result;
    }
}