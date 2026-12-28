namespace unnamed.GameMap;

/// <summary>
///     Which part of the 3D map the image of a tile shows.
/// </summary>
public enum TileShape
{
    Floor,

    /// Lower half of a wall that faces the viewer.
    WallBase,

    /// Upper half of a wall that faces the viewer.
    WallUpper,

    /// Top of a wall.
    Roof
}
