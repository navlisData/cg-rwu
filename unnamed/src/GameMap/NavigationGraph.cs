using OpenTK.Mathematics;

namespace Unnamed.GameMap;

/// <summary>
///     The walkable tiles of all floors and the steps between them.
/// </summary>
public sealed class NavigationGraph
{
    private static readonly Vector2i[] Directions =
        [(1, 0), (-1, 0), (0, 1), (0, -1), (1, 1), (1, -1), (-1, 1), (-1, -1)];

    private readonly Vector2i bottomLeftTile;
    private readonly int height;
    private readonly Step[]?[] steps;
    private readonly int width;

    public NavigationGraph(in IntermediateMap map, Vector2i bottomLeftTile)
    {
        this.bottomLeftTile = bottomLeftTile;
        this.width = map.Width;
        this.height = map.Height;
        this.steps = new Step[]?[this.width * this.height * Map.FloorCount];

        for (int floor = 0; floor < Map.FloorCount; floor += 1)
        for (int y = 0; y < this.height; y += 1)
        for (int x = 0; x < this.width; x += 1)
        {
            if (map.IsWalkable(x, y, floor))
            {
                this.steps[this.ToNode(x, y, floor)] = this.FindSteps(map, x, y, floor);
            }
        }
    }

    /// <summary>
    ///     Upper limit for node numbers. Walls have a number too, but are never part of a step.
    /// </summary>
    public int NodeCount => this.steps.Length;

    public bool IsWalkable(int node)
    {
        return this.steps[node] is not null;
    }

    public ReadOnlySpan<Step> StepsFrom(int node)
    {
        return this.steps[node];
    }

    /// <summary>
    ///     Finds the walkable tile at a world position.
    /// </summary>
    public bool TryGetNode(Vector3 position, out int node)
    {
        return this.TryGetNode(ToTile(position.Xy), Map.FloorAt(position.Z), out node);
    }

    public Vector3 CenterOf(int node)
    {
        (int floor, int onFloor) = Math.DivRem(node, this.width * this.height);
        Vector2i tile = this.bottomLeftTile + new Vector2i(onFloor % this.width, onFloor / this.width);
        return new Vector3((tile.ToVector2() + new Vector2(0.5f)) * Map.TileSize) { Z = floor * Map.WallHeight };
    }

    /// <summary>
    ///     Returns <c>true</c> if something of the given width can move in a straight line without leaving the floor.
    /// </summary>
    public bool IsClear(Vector3 from, Vector3 to, float halfWidth)
    {
        int floor = Map.FloorAt(from.Z);
        Vector2 side = new(halfWidth, 0f);
        return floor == Map.FloorAt(to.Z) &&
               this.IsClear(from.Xy - side, to.Xy - side, floor) &&
               this.IsClear(from.Xy + side, to.Xy + side, floor);
    }

    // Visits every tile on the line, see Amanatides and Woo, "A Fast Voxel Traversal Algorithm for Ray Tracing".
    private bool IsClear(Vector2 from, Vector2 to, int floor)
    {
        Vector2i tile = ToTile(from);
        Vector2i end = ToTile(to);
        Vector2 delta = to - from;
        Vector2i direction = new(Math.Sign(delta.X), Math.Sign(delta.Y));
        Vector2 perTile = new(MathF.Abs(Map.TileSize / delta.X), MathF.Abs(Map.TileSize / delta.Y));
        Vector2 next = new(
            TimeToBorder(from.X, delta.X, tile.X),
            TimeToBorder(from.Y, delta.Y, tile.Y));

        int remaining = Math.Abs(end.X - tile.X) + Math.Abs(end.Y - tile.Y);
        while (this.TryGetNode(tile, floor, out _))
        {
            if (remaining == 0)
            {
                return true;
            }

            remaining -= 1;
            if (next.X < next.Y)
            {
                tile.X += direction.X;
                next.X += perTile.X;
            }
            else
            {
                tile.Y += direction.Y;
                next.Y += perTile.Y;
            }
        }

        return false;

        static float TimeToBorder(float from, float delta, int tile)
        {
            if (delta == 0f)
            {
                return float.PositiveInfinity;
            }

            float border = (delta > 0f ? tile + 1 : tile) * Map.TileSize;
            return (border - from) / delta;
        }
    }

    private Step[] FindSteps(in IntermediateMap map, int x, int y, int floor)
    {
        List<Step> found = [];
        foreach (Vector2i d in Directions)
        {
            // Diagonal steps must not cut the corner of a wall.
            if (map.IsWalkable(x + d.X, y + d.Y, floor) && map.IsWalkable(x + d.X, y, floor) &&
                map.IsWalkable(x, y + d.Y, floor))
            {
                found.Add(new Step(this.ToNode(x + d.X, y + d.Y, floor), d.EuclideanLength * Map.TileSize));
            }
        }

        return [.. found];
    }

    private bool TryGetNode(Vector2i tile, int floor, out int node)
    {
        Vector2i local = tile - this.bottomLeftTile;
        node = this.ToNode(local.X, local.Y, floor);
        return local.X >= 0 && local.X < this.width && local.Y >= 0 && local.Y < this.height &&
               floor is >= 0 and < Map.FloorCount && this.IsWalkable(node);
    }

    private int ToNode(int x, int y, int floor)
    {
        return x + (this.width * (y + (this.height * floor)));
    }

    private static Vector2i ToTile(Vector2 position)
    {
        return new Vector2i((int)MathF.Floor(position.X / Map.TileSize), (int)MathF.Floor(position.Y / Map.TileSize));
    }

    /// <param name="To">The node this step leads to.</param>
    /// <param name="Length">The length of the step in world units.</param>
    public readonly record struct Step(int To, float Length);
}