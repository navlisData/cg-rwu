using Engine.Ecs;
using Engine.Ecs.Querying;

using Xunit;

namespace Engine.Tests.Ecs;

/// <summary>
///     Applies random operations to a world and to a simple model of it, which must always agree.
/// </summary>
public sealed class RandomOperationsTests
{
    private static readonly Query Both = new QueryBuilder().With<A>().With<B>().Build();
    private static readonly Query OnlyA = new QueryBuilder().With<A>().Without<B>().Build();
    private static readonly Query AnyOfAB = new QueryBuilder().With<C>().WithAny<A, B>().Build();

    [Theory]
    [InlineData(1, 0, false)]
    [InlineData(2, 100, false)]
    [InlineData(3, 0, true)]
    [InlineData(4, 100, true)]
    public void WorldMatchesModel(int seed, int otherComponentTypes, bool useCommands)
    {
        Random random = new(seed);
        World world = new();
        Dictionary<Entity, Model> model = [];
        List<Entity> destroyed = [];

        AddNested<int>(world, world.CreateEntity(), otherComponentTypes);

        for (int step = 0; step < 5000; step++)
        {
            if (model.Count == 0 || random.Next(4) == 0)
            {
                Entity created = useCommands ? world.Commands.Create().ToEntity() : world.CreateEntity();
                model.Add(created, new Model());
                continue;
            }

            Entity e = model.Keys.ElementAt(random.Next(model.Count));
            if (random.Next(10) == 0)
            {
                if (useCommands)
                {
                    world.Commands.On(e).Destroy();
                }
                else
                {
                    world.DestroyEntity(e);
                }

                model.Remove(e);
                destroyed.Add(e);
                continue;
            }

            int? value = random.Next(3) == 0 ? null : random.Next();
            Model expected = model[e];
            switch (random.Next(3))
            {
                case 0:
                    Set<A>(world, useCommands, e, value is { } a ? new A(a) : null);
                    expected.A = value;
                    break;
                case 1:
                    Set<B>(world, useCommands, e, value is { } b ? new B(b) : null);
                    expected.B = value;
                    break;
                default:
                    Set<C>(world, useCommands, e, value is { } c ? new C(c) : null);
                    expected.C = value;
                    break;
            }

            if (step % 50 == 0)
            {
                world.Commands.Apply();
                AssertSame(world, model, destroyed);
            }
        }

        world.Commands.Apply();
        AssertSame(world, model, destroyed);
    }

    private static void AssertSame(World world, Dictionary<Entity, Model> model, List<Entity> destroyed)
    {
        foreach ((Entity e, Model expected) in model)
        {
            Assert.Equal(expected.A, world.Has<A>(e) ? world.Get<A>(e).Value : null);
            Assert.Equal(expected.B, world.Has<B>(e) ? world.Get<B>(e).Value : null);
            Assert.Equal(expected.C, world.Has<C>(e) ? world.Get<C>(e).Value : null);
        }

        Assert.DoesNotContain(destroyed, e => world.IsAlive(e));

        AssertQuery(Both, m => m.A.HasValue && m.B.HasValue);
        AssertQuery(OnlyA, m => m.A.HasValue && !m.B.HasValue);
        AssertQuery(AnyOfAB, m => m.C.HasValue && (m.A.HasValue || m.B.HasValue));
        return;

        void AssertQuery(Query query, Func<Model, bool> matches)
        {
            Assert.Equal(
                model.Where(entry => matches(entry.Value)).Select(entry => entry.Key).OrderBy(e => e.Id),
                QueryTests.Run(world, query).OrderBy(e => e.Id));
        }
    }

    private static void Set<T>(World world, bool useCommands, Entity e, T? value) where T : struct
    {
        switch (useCommands, value)
        {
            case (true, { } component):
                world.Commands.On(e).Add(component);
                break;
            case (true, null):
                world.Commands.On(e).Remove<T>();
                break;
            case (false, { } component):
                world.Add(e, component);
                break;
            case (false, null):
                world.Remove<T>(e);
                break;
        }
    }

    private static void AddNested<T>(World world, Entity e, int depth)
    {
        if (depth == 0)
        {
            return;
        }

        world.Add(e, new Nested<T>());
        AddNested<Nested<T>>(world, e, depth - 1);
    }

    private sealed class Model
    {
        public int? A;
        public int? B;
        public int? C;
    }
}