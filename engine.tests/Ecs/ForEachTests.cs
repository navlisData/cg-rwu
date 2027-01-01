using Engine.Ecs;
using Engine.Ecs.Systems;

using Xunit;

namespace Engine.Tests.Ecs;

public sealed class ForEachTests
{
    private readonly World world = new();

    public ForEachTests()
    {
        this.world.AddResource(new Factor(10));
        this.world.AddResource(new Sum(0));
    }

    [Fact]
    public void FillsParametersInAnyOrder()
    {
        Entity e = this.world.Create().Add(new A(1)).Add(new B(2)).ToEntity();
        this.world.Create().Add(new A(100));
        ParameterSystem system = new();

        system.Run(this.world);
        this.world.Commands.Apply();

        Assert.Equal([e], system.Visited);
        Assert.Equal(21, this.world.Get<A>(e).Value);
        Assert.Equal(21, this.world.GetResource<Sum>().Value);
        Assert.True(this.world.Has<C>(e));
    }

    [Fact]
    public void AppliesFilters()
    {
        Entity both = this.world.Create().Add(new A()).Add(new B()).Add(new C()).ToEntity();
        Entity onlyB = this.world.Create().Add(new A()).Add(new B()).ToEntity();
        this.world.Create().Add(new A());
        this.world.Create().Add(new B());
        this.world.Create().Add(new A()).Add(new B()).Add(new Factor());
        FilterSystem system = new();

        system.Run(this.world);

        Assert.Equal([both, onlyB], system.Visited);
    }
}

/// <summary>
///     Only has to compile: the generated part must work without repeating the constraints.
/// </summary>
public sealed partial class GenericSystem<T, TOther> : BaseSystem
    where T : struct, IComparable<T>
    where TOther : class, new()
{
    [ForEach]
    private static void Update(in A a)
    {
    }
}

public record struct Factor(int Value);

public record struct Sum(int Value);

public sealed partial class ParameterSystem : BaseSystem
{
    public List<Entity> Visited { get; } = [];

    [ForEach]
    private void Update(WorldView world, [Resource] in Factor factor, ref A a, Entity entity, [Resource] ref Sum sum, in B b,
        EntityHandle handle)
    {
        a.Value += b.Value * factor.Value;
        sum.Value += a.Value;
        handle.Commands.Add(new C());
        Assert.True(world.IsAlive(entity));
        this.Visited.Add(entity);
    }
}

public sealed partial class FilterSystem : BaseSystem
{
    public List<Entity> Visited { get; } = [];

    [ForEach]
    [With<A>]
    [WithAny<B, C>]
    [Without<Factor>]
    private void Update(Entity entity)
    {
        this.Visited.Add(entity);
    }
}