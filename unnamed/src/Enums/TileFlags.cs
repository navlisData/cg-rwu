namespace Unnamed.Enums;

[Flags]
public enum TileFlags
{
    None = 0,
    Walkable = 1 << 0,
    Path = 1 << 1,

    /// Characters can stand on top of this wall, unless it is the last row at the back.
    Roof = 1 << 2,

    /// Leads up to the wall behind this tile. Stairs are two tiles wide.
    Stairs = 1 << 3,

    /// A wall with a passage below, that leads away from the viewer and is one tile wide.
    Bridge = 1 << 4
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

    public static bool IsBridge(this TileFlags tile)
    {
        return (tile & TileFlags.Bridge) == TileFlags.Bridge;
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