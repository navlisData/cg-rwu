namespace Unnamed.Enums;

[Flags]
public enum TileFlags
{
    None = 0,
    Walkable = 1 << 0,
    Path = 1 << 1,

    /// Characters can stand on top of this wall.
    Roof = 1 << 2,

    /// Leads up to the wall behind this tile. Stairs are two tiles wide.
    Stairs = 1 << 3
}

public static class TileFlagsExtension
{
    public static bool IsWalkable(this TileFlags tile)
    {
        return (tile & TileFlags.Walkable) == TileFlags.Walkable;
    }

    public static bool IsPath(this TileFlags tile)
    {
        return (tile & TileFlags.Path) == TileFlags.Path;
    }

    public static bool IsStairs(this TileFlags tile)
    {
        return (tile & TileFlags.Stairs) == TileFlags.Stairs;
    }

    public static bool HasRoof(this TileFlags tile)
    {
        return (tile & TileFlags.Roof) == TileFlags.Roof;
    }

    public static bool IsWall(this TileFlags tile)
    {
        return !IsWalkable(tile);
    }
}