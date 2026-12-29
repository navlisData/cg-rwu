using Engine.Ecs;
using Engine.Ecs.Systems;
using Engine.Rendering;

using OpenTK.Mathematics;

using Unnamed.Components.Physics;
using Unnamed.Components.Tags;
using Unnamed.Enums;
using Unnamed.GameMap;
using Unnamed.Systems;

using Xunit;

namespace Unnamed.Tests.Systems;

public sealed class FollowingTests
{
    [Theory]
    [InlineData(1f, 1f, 1.3f, false)]
    [InlineData(1f, 1f, 1.4f, true)]
    [InlineData(1f, 3f, 2.6f, false)]
    [InlineData(1f, 3f, 2.7f, true)]
    public void BiggerEnemiesKeepMoreDistance(float radius, float otherRadius, float distance, bool walksStraight)
    {
        World world = new();
        world.AddState(GameState.InGame);
        TileFlags[,] map = new TileFlags[5, 5];
        for (int y = 0; y < 5; y += 1)
        for (int x = 0; x < 5; x += 1)
        {
            map[x, y] = TileFlags.Walkable;
        }

        Entity target = world.Create()
            .Add(new Transform { Position = new Vector3(18f, 10f, 0f) })
            .Add(new PathsToHere(new NavigationGraph(map, Vector2i.Zero)))
            .ToEntity();
        Entity enemy = world.Create()
            .Add(new Transform { Position = new Vector3(6f, 10f, 0f), Size = Vector2.One, Scale = 2f * radius })
            .Add(new Follows { Target = target, FollowRadius = 100f, Speed = 1f })
            .Add(new Enemy())
            .ToEntity();
        world.Create()
            .Add(new Transform
            {
                Position = new Vector3(6f, 10f + distance, 0f),
                Size = Vector2.One,
                Scale = 2f * otherRadius
            })
            .Add(new Enemy());

        new SystemScheduler<GameState>()
            .Add(new PathfindingSystem().Run)
            .Add(new FollowingSystem().Run)
            .Run(world);

        Vector2 direction = world.Get<Velocity>(enemy).Direction;
        Assert.Equal(walksStraight, direction.Y == 0f);
        Assert.True(direction.Y <= 0f);
    }

    [Fact]
    public void EveryoneFollowsTheirOwnTarget()
    {
        World world = new();
        world.AddState(GameState.InGame);
        NavigationGraph graph = new(new TileFlags[,]
        {
            { TileFlags.Walkable }, { TileFlags.Walkable }, { TileFlags.Walkable }
        }, Vector2i.Zero);
        Entity left = CreateTarget(1f);
        Entity right = CreateTarget(11f);
        Entity toLeft = CreateFollower(left, 10f);
        Entity toRight = CreateFollower(right, 10f);
        Entity tooFar = CreateFollower(right, 4f);

        new SystemScheduler<GameState>()
            .Add(new PathfindingSystem().Run)
            .Add(new FollowingSystem().Run)
            .Run(world);

        Assert.Equal(-Vector2.UnitX, world.Get<Velocity>(toLeft).Direction);
        Assert.Equal(Vector2.UnitX, world.Get<Velocity>(toRight).Direction);
        Assert.False(world.Has<Velocity>(tooFar));
        return;

        Entity CreateTarget(float x)
        {
            return world.Create()
                .Add(new Transform { Position = new Vector3(x, 2f, 0f) })
                .Add(new PathsToHere(graph))
                .ToEntity();
        }

        Entity CreateFollower(Entity target, float radius)
        {
            return world.Create()
                .Add(new Transform { Position = new Vector3(6f, 2f, 0f), Size = Vector2.One })
                .Add(new Follows { Target = target, FollowRadius = radius, Speed = 1f })
                .ToEntity();
        }
    }
}