using OpenTK.Mathematics;

using Unnamed.Components.Physics;
using Unnamed.Enums;
using Unnamed.GameMap;
using Unnamed.GameMap.MapGeneration;

using Xunit;

namespace Unnamed.Tests.GameMap;

public sealed class PathfindingTests
{
    private const float HalfWidth = 0.5f;

    [Fact]
    public void GeneratedMapsAreConnected()
    {
        for (int seed = 0; seed < 100; seed += 1)
        {
            IntermediateMap map = new TileFlags[80, 80];
            List<Vector2i> rooms = new GraphBasedGenerator(new Random(seed)).GenerateMap(map);
            NavigationGraph graph = new(map, (-32, -32));
            PathsToHere paths = new(graph);

            paths.MoveTo(new Vector3((rooms[0] + new Vector2(-31.5f)) * Map.TileSize));

            for (int node = 0; node < graph.NodeCount; node += 1)
            {
                Vector3 center = graph.CenterOf(node);
                // Very temporary fix for our stair-less situation
                bool isOnGround = Map.FloorAt(center.Z) == 0;
                Assert.True(!isOnGround || !graph.IsWalkable(node) || float.IsFinite(paths.DistanceFrom(center)),
                    $"Tile {node} can't be reached with seed {seed}");
            }
        }
    }

    [Fact]
    public void WalksAroundWalls()
    {
        PathsToHere paths = Paths(
            ".....",
            ".###.",
            ".#P#.",
            ".#.#.",
            ".....");
        paths.MoveTo(Center(2, 2));

        // Four steps down and to the side, because diagonal steps must not cut corners.
        Assert.Equal(4 * Map.TileSize, paths.DistanceFrom(Center(0, 0)), 0.001f);
        Assert.Equal(Center(2, 0), paths.NextPoint(Center(0, 0), HalfWidth));
        Assert.Equal(Center(2, 2), paths.NextPoint(Center(2, 0), HalfWidth));
        Assert.Equal(float.PositiveInfinity, paths.DistanceFrom(Center(1, 2)));
        Assert.Equal(float.PositiveInfinity, paths.DistanceFrom(Center(-1, 0)));
    }

    [Fact]
    public void WalksStraightThroughOpenSpace()
    {
        PathsToHere paths = Paths(
            "......",
            "......",
            "......");
        Vector3 player = Center(5, 1) + new Vector3(1f, 0.5f, 0f);
        paths.MoveTo(player);

        Assert.Equal(player, paths.NextPoint(Center(0, 0), HalfWidth));
    }

    [Fact]
    public void WalksUpTheStairs()
    {
        PathsToHere paths = Paths(
            "....",
            "####",
            "####",
            ".SS.",
            "....");
        Vector3 roof = Center(0, 2) + new Vector3(0f, 0f, Map.WallHeight);
        Vector3 stairs = Center(1, 1) + new Vector3(0f, 0f, Map.WallHeight / 2f);
        paths.MoveTo(roof);

        // The stairs can't be entered from the side.
        Assert.Equal(Center(0, 0), paths.NextPoint(Center(0, 1), HalfWidth));
        Assert.Equal(stairs, paths.NextPoint(Center(1, 0), HalfWidth));
        Assert.Equal(roof + new Vector3(Map.TileSize, 0f, 0f), paths.NextPoint(stairs, HalfWidth));
    }

    [Fact]
    public void WalksOverAndUnderBridges()
    {
        PathsToHere paths = Paths(
            "...",
            "#B#",
            "#B#",
            "...");
        Vector3 up = new(0f, 0f, Map.WallHeight);

        paths.MoveTo(Center(1, 3));
        Assert.Equal(Center(1, 3), paths.NextPoint(Center(1, 0), HalfWidth));
        Assert.Equal(float.PositiveInfinity, paths.DistanceFrom(Center(1, 1) + up));

        paths.MoveTo(Center(2, 1) + up);
        Assert.Equal(Center(2, 1) + up, paths.NextPoint(Center(0, 1) + up, HalfWidth));
        Assert.Equal(float.PositiveInfinity, paths.DistanceFrom(Center(1, 1)));
    }

    [Fact]
    public void HasNoWayBetweenSeparateAreas()
    {
        PathsToHere paths = Paths(
            ".#.",
            "#.#");
        paths.MoveTo(Center(0, 1));

        Assert.Equal(float.PositiveInfinity, paths.DistanceFrom(Center(1, 0)));
    }

    [Theory]
    [InlineData(0.6f, true)]
    [InlineData(0.4f, false)]
    public void LineIsBlockedIfTheSideTouchesAWall(float distanceToWall, bool expected)
    {
        NavigationGraph graph = Graph(
            "..",
            "#.",
            "..");
        float x = Map.TileSize + distanceToWall;

        Assert.Equal(expected, graph.IsClear(new Vector3(x, 1f, 0f), new Vector3(x, 11f, 0f), HalfWidth));
        Assert.Equal(expected, graph.IsClear(new Vector3(x, 11f, 0f), new Vector3(x, 1f, 0f), HalfWidth));
    }

    private static PathsToHere Paths(params string[] rows)
    {
        return new PathsToHere(Graph(rows));
    }

    /// <summary>
    ///     The last row is the bottom of the map, <c>#</c> is a wall, <c>S</c> are stairs and <c>B</c> is a bridge.
    /// </summary>
    private static NavigationGraph Graph(params string[] rows)
    {
        TileFlags[,] map = new TileFlags[rows[0].Length, rows.Length];
        for (int y = 0; y < rows.Length; y += 1)
        for (int x = 0; x < rows[0].Length; x += 1)
        {
            map[x, y] = rows[rows.Length - 1 - y][x] switch
            {
                '#' => TileFlags.None,
                'S' => TileFlags.Walkable | TileFlags.Stairs,
                'B' => TileFlags.Bridge,
                _ => TileFlags.Walkable
            };
        }

        return new NavigationGraph(map, Vector2i.Zero);
    }

    private static Vector3 Center(int x, int y)
    {
        return new Vector3(x + 0.5f, y + 0.5f, 0f) * Map.TileSize;
    }
}