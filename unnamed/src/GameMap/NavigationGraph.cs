using OpenTK.Mathematics;

using Unnamed.Enums;

namespace Unnamed.GameMap;

/// <summary>
///     The walkable tiles of a level and the steps between them.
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
        this.steps = new Step[]?[this.width * this.height];

        for (int y = 0; y < this.height; y += 1)
        for (int x = 0; x < this.width; x += 1)
        {
            if (map[x, y].IsWalkable())
            {
                this.steps[x + (y * this.width)] = this.FindSteps(map, x, y);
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
    public bool TryGetNode(Vector2 position, out int node)
    {
        return this.TryGetNode(ToTile(position), out node);
    }

    public Vector2 CenterOf(int node)
    {
        Vector2i tile = this.bottomLeftTile + new Vector2i(node % this.width, node / this.width);
        return (tile.ToVector2() + new Vector2(0.5f)) * Map.TileSize;
    }

    /// <summary>
    ///     Returns <c>true</c> if something of the given width can move in a straight line without touching a wall.
    /// </summary>
    public bool IsClear(Vector2 from, Vector2 to, float halfWidth)
    {
        Vector2 side = new(halfWidth, 0f);
        return this.IsClear(from - side, to - side) && this.IsClear(from + side, to + side);
    }

    // Visits every tile on the line, see Amanatides and Woo, "A Fast Voxel Traversal Algorithm for Ray Tracing".
    private bool IsClear(Vector2 from, Vector2 to)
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
        while (this.TryGetNode(tile, out _))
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

    private Step[] FindSteps(in IntermediateMap map, int x, int y)
    {
        List<Step> found = [];
        foreach (Vector2i d in Directions)
        {
            // Diagonal steps must not cut the corner of a wall.
            if (map[x + d.X, y + d.Y].IsWalkable() && map[x + d.X, y].IsWalkable() && map[x, y + d.Y].IsWalkable())
            {
                found.Add(new Step(x + d.X + ((y + d.Y) * this.width), d.EuclideanLength * Map.TileSize));
            }
        }

        return [.. found];
    }

    private bool TryGetNode(Vector2i tile, out int node)
    {
        Vector2i local = tile - this.bottomLeftTile;
        node = local.X + (local.Y * this.width);
        return local.X >= 0 && local.X < this.width && local.Y >= 0 && local.Y < this.height && this.IsWalkable(node);
    }

    private static Vector2i ToTile(Vector2 position)
    {
        return new Vector2i((int)MathF.Floor(position.X / Map.TileSize), (int)MathF.Floor(position.Y / Map.TileSize));
    }

    /// <param name="To">The node this step leads to.</param>
    /// <param name="Length">The length of the step in world units.</param>
    public readonly record struct Step(int To, float Length);
}