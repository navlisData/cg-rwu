using OpenTK.Mathematics;

using Unnamed.Enums;

namespace Unnamed.GameMap;

/// <summary>
///     The walkable tiles of all floors and the steps between them.
/// </summary>
public sealed class NavigationGraph
{
    private static readonly Vector2i[] Directions =
        [(1, 0), (-1, 0), (0, 1), (0, -1), (1, 1), (1, -1), (-1, 1), (-1, -1)];

    /// Half a tile on the level and half the stairs, which look three tiles long.
    private const float StairsLength = 2f * Map.TileSize;

    private readonly Vector2i bottomLeftTile;
    private readonly IntermediateMap map;
    private readonly Step[]?[] steps;

    public NavigationGraph(in IntermediateMap map, Vector2i bottomLeftTile)
    {
        this.bottomLeftTile = bottomLeftTile;
        this.map = map;
        this.steps = new Step[]?[this.map.Width * this.map.Height * Map.FloorCount];

        for (int floor = 0; floor < Map.FloorCount; floor += 1)
        for (int y = 0; y < this.map.Height; y += 1)
        for (int x = 0; x < this.map.Width; x += 1)
        {
            if (map.IsWalkable(x, y, floor))
            {
                this.steps[this.ToNode(x, y, floor)] = this.FindSteps(x, y, floor);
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
    ///     Returns <c>true</c> if there is a way between all walkable tiles.
    /// </summary>
    public bool IsConnected()
    {
        bool[] visited = new bool[this.NodeCount];
        Stack<int> open = new();
        int start = Array.FindIndex(this.steps, s => s is not null);
        if (start >= 0)
        {
            visited[start] = true;
            open.Push(start);
        }

        while (open.TryPop(out int node))
        {
            foreach (Step step in this.StepsFrom(node))
            {
                if (!visited[step.To])
                {
                    visited[step.To] = true;
                    open.Push(step.To);
                }
            }
        }

        return !this.steps.Where((s, node) => s is not null && !visited[node]).Any();
    }

    /// <summary>
    ///     Finds the walkable tile at a world position.
    /// </summary>
    public bool TryGetNode(Vector3 position, out int node)
    {
        // Stairs belong to the ground, no matter how far up they are.
        Vector2i tile = ToTile(position.Xy);
        return (this.TryGetNode(tile, 0, out node) && this.IsStairs(node)) ||
               this.TryGetNode(tile, Map.FloorAt(position.Z), out node);
    }

    public Vector3 CenterOf(int node)
    {
        (int floor, int onFloor) = Math.DivRem(node, this.map.Width * this.map.Height);
        Vector2i tile = this.bottomLeftTile + new Vector2i(onFloor % this.map.Width, onFloor / this.map.Width);
        float height = this.IsStairs(node) ? Map.WallHeight / 2f : floor * Map.WallHeight;
        return new Vector3((tile.ToVector2() + new Vector2(0.5f)) * Map.TileSize) { Z = height };
    }

    /// <summary>
    ///     Returns <c>true</c> if something of the given width can move in a straight line without leaving the floor
    ///     or crossing stairs.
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
    // https://www.researchgate.net/publication/2611491_A_Fast_Voxel_Traversal_Algorithm_for_Ray_Tracing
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
        while (this.TryGetNode(tile, floor, out int node) && !this.IsStairs(node))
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

    private Step[] FindSteps(int x, int y, int floor)
    {
        List<Step> found = [];
        if (floor == 0 && this.map[x, y].IsStairs())
        {
            AddIf(this.map[x - 1, y].IsStairs(), x - 1, y, 0, Map.TileSize);
            AddIf(this.map[x + 1, y].IsStairs(), x + 1, y, 0, Map.TileSize);
            AddIf(IsLevel(x, y - 1, 0), x, y - 1, 0, StairsLength);
            AddIf(IsLevel(x, y + 1, 1), x, y + 1, 1, StairsLength);
            return [.. found];
        }

        foreach (Vector2i d in Directions)
        {
            // Diagonal steps must not cut the corner of a wall.
            bool isFree = IsLevel(x + d.X, y + d.Y, floor) && IsLevel(x + d.X, y, floor) && IsLevel(x, y + d.Y, floor);
            AddIf(isFree, x + d.X, y + d.Y, floor, d.EuclideanLength * Map.TileSize);
        }

        int stairs = floor == 0 ? y + 1 : y - 1;
        AddIf(this.map[x, stairs].IsStairs(), x, stairs, 0, StairsLength);
        return [.. found];

        bool IsLevel(int toX, int toY, int toFloor)
        {
            return this.map.IsWalkable(toX, toY, toFloor) && (toFloor > 0 || !this.map[toX, toY].IsStairs());
        }

        void AddIf(bool condition, int toX, int toY, int toFloor, float length)
        {
            if (condition)
            {
                found.Add(new Step(this.ToNode(toX, toY, toFloor), length));
            }
        }
    }

    private bool IsStairs(int node)
    {
        return node < this.map.Width * this.map.Height &&
               this.map[node % this.map.Width, node / this.map.Width].IsStairs();
    }

    private bool TryGetNode(Vector2i tile, int floor, out int node)
    {
        Vector2i local = tile - this.bottomLeftTile;
        node = this.ToNode(local.X, local.Y, floor);
        return local.X >= 0 && local.X < this.map.Width && local.Y >= 0 && local.Y < this.map.Height &&
               floor is >= 0 and < Map.FloorCount && this.IsWalkable(node);
    }

    private int ToNode(int x, int y, int floor)
    {
        return x + (this.map.Width * (y + (this.map.Height * floor)));
    }

    private static Vector2i ToTile(Vector2 position)
    {
        return new Vector2i((int)MathF.Floor(position.X / Map.TileSize), (int)MathF.Floor(position.Y / Map.TileSize));
    }

    /// <param name="To">The node this step leads to.</param>
    /// <param name="Length">The length of the step in world units.</param>
    public readonly record struct Step(int To, float Length);
}