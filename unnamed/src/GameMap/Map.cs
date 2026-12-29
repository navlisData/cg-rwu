using System.Diagnostics;

using Engine.Ecs;

using Engine.Rendering;

using Engine.TextureProcessing;

using OpenTK.Mathematics;

using Unnamed.Components.Map;
using Unnamed.Enums;
using Unnamed.GameMap.MapGeneration;

namespace Unnamed.GameMap;

/// <summary>
///     Central manager for spatial world data. Owns chunk entities, handles tile lookup,
///     and bridges static tile data with ECS-driven entities.
/// </summary>
public struct Map
{
    /// <summary>
    ///     Amount of vertical/horizontal cells in a map chunk
    /// </summary>
    public const int ChunkSize = 16;

    /// <summary>
    ///     GameMap tile width/height
    /// </summary>
    public const float TileSize = 4;

    /// <summary>
    ///     Walls are two tiles high.
    /// </summary>
    public const float WallHeight = 2 * TileSize;

    /// <summary>
    ///     Tile images are 32 pixels wide.
    /// </summary>
    public const float PixelsPerUnit = 32 / TileSize;

    /// <summary>
    ///     The ground and the top of the walls.
    /// </summary>
    public const int FloorCount = 2;

    /// <summary>
    ///     Characters climb the stairs step by step, but can't enter them from the side.
    /// </summary>
    private const float MaxStepHeight = 1f;

    private readonly Dictionary<Vector2i, Entity> chunks = [];
    private readonly List<Vector3> validPositions;

    private int validPositionsIndex;

    public Map()
    {
        this.validPositions = [];
    }

    /// <summary>
    ///     Defines the current extents of the currently generated world in chunk coordinates.
    /// </summary>
    /// <remarks>
    ///     The bounds are inclusive and expressed in a Cartesian coordinate system.
    ///     <para>
    ///         Horizontal extent:
    ///         <list type="bullet">
    ///             <item>
    ///                 <description><c>Left</c> ≤ X ≤ <c>Right</c></description>
    ///             </item>
    ///         </list>
    ///         Vertical extent:
    ///         <list type="bullet">
    ///             <item>
    ///                 <description><c>Down</c> ≤ Y ≤ <c>Up</c></description>
    ///             </item>
    ///         </list>
    ///         Note that <c>Up</c> is greater than <c>Down</c>, unlike screen-space
    ///         coordinate systems where Y typically increases downward.
    ///     </para>
    /// </remarks>
    public (int Left, int Right, int Up, int Down) CurrentWorldBounds { get; private set; }

    /// <summary>
    ///     Returns the chunk entity for a position in chunk-space, creating one if necessary.
    /// </summary>
    public Entity GetOrCreateChunk(World world, Vector2i chunkPos)
    {
        if (!this.chunks.TryGetValue(chunkPos, out Entity chunk))
        {
            chunk = world.CreateEntity();
            world.Add(chunk, new TileGrid { Tiles = new Tile[ChunkSize * ChunkSize] });
            this.chunks.Add(chunkPos, chunk);
        }

        return chunk;
    }

    /// <summary>
    ///     Retrieves the tile at a world position.
    /// </summary>
    public readonly Tile? GetTileAt(WorldView world, Vector2 position)
    {
        (Vector2i chunkPos, Vector2i tilePos) = ToChunkAndTile(position);

        if (!this.chunks.TryGetValue(chunkPos, out Entity chunk))
        {
            return null;
        }

        ref TileGrid grid = ref world.Get<TileGrid>(chunk);
        return grid.Tiles[tilePos.X + (tilePos.Y * ChunkSize)];
    }

    /// <summary>
    ///     Returns <c>true</c> if the tile at the position is a wall else <c>false</c>.
    ///     <remarks>
    ///         Returns <c>true</c> for tiles that are empty or outside the current map
    ///     </remarks>
    /// </summary>
    public readonly bool IsWallAt(WorldView world, Vector2 position)
    {
        Tile? tile = this.GetTileAt(world, position);

        return !tile.HasValue || tile.Value.Flags.IsWall();
    }

    /// <summary>
    ///     Finds the height a character has after a small step to the position.
    /// </summary>
    /// <param name="world">The world that contains the map's chunks.</param>
    /// <param name="position">Where the character wants to go, at its current height.</param>
    /// <param name="height">The height of the ground, roof or stairs at the position.</param>
    /// <returns><c>false</c> if nobody can stand there, or if it is too far up or down.</returns>
    public readonly bool TryStepTo(WorldView world, Vector3 position, out float height)
    {
        TileFlags flags = this.GetTileAt(world, position.Xy)?.Flags ?? TileFlags.None;
        height = SurfaceHeight(flags, position);
        bool isSolid = !flags.IsWalkable() && !flags.IsBridge() && !flags.HasRoof();
        return !isSolid && MathF.Abs(height - position.Z) <= MaxStepHeight;
    }

    /// <summary>
    ///     Returns <c>true</c> if something can fly through the position.
    /// </summary>
    public readonly bool CanFlyThrough(WorldView world, Vector3 position)
    {
        Tile? tile = this.GetTileAt(world, position.Xy);
        return tile.HasValue && position.Z >= SurfaceHeight(tile.Value.Flags, position);
    }

    /// <summary>
    ///     Returns <c>true</c> if the tile at the position has stairs.
    /// </summary>
    public readonly bool IsStairsAt(WorldView world, Vector2 position)
    {
        return this.GetTileAt(world, position) is { } tile && tile.Flags.IsStairs();
    }

    /// <summary>
    ///     Returns the number of the floor that is closest to a height.
    /// </summary>
    public static int FloorAt(float height)
    {
        return (int)MathF.Round(height / WallHeight);
    }

    /// <summary>
    ///     Returns <c>true</c> if the tile at the position is a path else <c>false</c>.
    /// </summary>
    public readonly bool IsPathAt(WorldView world, Vector2 position)
    {
        Tile? tile = this.GetTileAt(world, position);

        return !tile.HasValue || tile.Value.Flags.IsPath();
    }

    private static float SurfaceHeight(TileFlags flags, Vector3 position)
    {
        if (flags.IsStairs())
        {
            float row = position.Y / TileSize;
            return (row - MathF.Floor(row)) * WallHeight;
        }

        bool isInPassage = flags.IsBridge() && (FloorAt(position.Z) == 0 || !flags.HasRoof());
        return flags.IsWalkable() || isInPassage ? 0f : WallHeight;
    }

    private static (Vector2i Chunk, Vector2i Tile) ToChunkAndTile(Vector2 position)
    {
        Vector2i tile = new((int)MathF.Floor(position.X / TileSize), (int)MathF.Floor(position.Y / TileSize));

        // Integer division would round negative coordinates towards zero.
        Vector2i chunk = new((int)MathF.Floor(tile.X / (float)ChunkSize), (int)MathF.Floor(tile.Y / (float)ChunkSize));
        return (chunk, tile - (chunk * ChunkSize));
    }

    /// <summary>
    ///     Generates a rectangular region of chunks />
    ///     surrounded by a one chunk border of walls.
    /// </summary>
    /// <returns>The walkable tiles, for finding paths.</returns>
    public NavigationGraph GenerateMap(World world, IMapGenerator mapGenerator, SpriteMapper spriteMapper,
        Vector2i minChunk, Vector2i maxChunk)
    {
        Debug.Assert(minChunk.X <= maxChunk.X && minChunk.Y <= maxChunk.Y);

        this.CurrentWorldBounds = (minChunk.X, maxChunk.X, maxChunk.Y, minChunk.Y);

        int widthTiles = (Math.Abs(minChunk.X - maxChunk.X) + 1) * ChunkSize;
        int heightTiles = (Math.Abs(minChunk.Y - maxChunk.Y) + 1) * ChunkSize;
        Vector2i bottomLeftTile = minChunk * ChunkSize;

        IntermediateMap map = new TileFlags[widthTiles, heightTiles];

        this.validPositions.Clear();
        List<Vector2i> rooms = mapGenerator.GenerateMap(map);
        this.validPositions
            .AddRange(rooms.Select(p => new Vector3((bottomLeftTile + p).ToVector2() * TileSize))
                .OrderBy(_ => Random.Shared.Next()));

        for (int cy = minChunk.Y - 1, my = -1; cy <= maxChunk.Y + 1; cy += 1, my += 1)
        for (int cx = minChunk.X - 1, mx = -1; cx <= maxChunk.X + 1; cx += 1, mx += 1)
        {
            Vector2i chunkPos = new(cx, cy);
            Entity chunk = this.GetOrCreateChunk(world, chunkPos);
            TileGrid tileGrid = world.Get<TileGrid>(chunk);
            List<PlacedSprite> sprites = [];

            for (int ty = 0; ty < ChunkSize; ty += 1)
            for (int tx = 0; tx < ChunkSize; tx += 1)
            {
                int x = (mx * ChunkSize) + tx;
                int y = (my * ChunkSize) + ty;

                TileFlags flags = map[x, y];

                TileFlags roof = map.IsWalkable(x, y, 1) ? TileFlags.Roof : TileFlags.None;
                tileGrid.Tiles[tx + (ty * ChunkSize)] = new Tile(flags | roof);

                (StaticSprite ground, StaticSprite? overlay, TileShape shape) = spriteMapper.MapToSprite(x, y, map);
                Vector2i tile = (chunkPos * ChunkSize) + new Vector2i(tx, ty);
                Vector2 position = tile.ToVector2() * TileSize;

                // Characters can walk here and are hidden by the wall in front.
                bool isObstacle = shape == TileShape.Roof && map.IsWalkable(x, y, 0);
                if (isObstacle)
                {
                    Quad floor = Quad.Flat(new Vector3(position), new Vector2(TileSize));
                    sprites.Add(new PlacedSprite(spriteMapper.GetGround(flags), floor));
                }

                if (flags.IsBridge() && shape != TileShape.Roof)
                {
                    ground = spriteMapper.GetGround(flags);
                    overlay = shape == TileShape.WallBase ? spriteMapper.GetArch() : null;
                    shape = TileShape.Arch;
                    isObstacle = true;
                }

                PlaceTile(sprites, position, ground, overlay, shape, isObstacle);
                PlaceWallSides(sprites, position, ground, x, y, map);
                if (flags.IsStairs() && !map[x - 1, y].IsStairs())
                {
                    PlaceStairs(sprites, position, spriteMapper.GetStairs());
                }
            }

            world.Add(chunk, new SpriteGroup([.. sprites]));
        }

        return new NavigationGraph(map, bottomLeftTile);
    }

    /// <summary>
    ///     Puts the images of a tile where they belong in 3D, so that they show up on screen at the tile's position.
    /// </summary>
    private static void PlaceTile(List<PlacedSprite> sprites, Vector2 position, StaticSprite ground,
        StaticSprite? overlay, TileShape shape, bool isObstacle)
    {
        Vector2 size = new(TileSize);
        Vector3 corner = new(position);
        Quad floor = Quad.Flat(corner, size);
        if (shape == TileShape.Roof)
        {
            floor = floor.TowardsViewer(WallHeight);
        }

        sprites.Add(new PlacedSprite(ground, floor, isObstacle));
        if (overlay is null)
        {
            return;
        }

        sprites.Add(new PlacedSprite(overlay, shape switch
        {
            TileShape.WallBase => Quad.Standing(corner, size),
            TileShape.Arch => Quad.Standing(corner - new Vector3(TileSize / 2f, 0f, 0f), 2f * size)
                .TowardsViewer(0.01f),
            TileShape.WallUpper => Quad.Standing(corner, size).TowardsViewer(TileSize),
            _ => floor.TowardsViewer(0.01f)
        }, isObstacle));
    }

    private static void PlaceStairs(List<PlacedSprite> sprites, Vector2 position, StaticSprite sprite)
    {
        Quad slope = new(new Vector3(position.X, position.Y + TileSize, WallHeight), new Vector3(2f * TileSize, 0f, 0f),
            new Vector3(0f, -TileSize, -WallHeight));
        sprites.Add(new PlacedSprite(sprite, slope.TowardsViewer(0.01f)));
    }

    /// <summary>
    ///     Closes the left and right ends of walls. They are never visible, but light must not shine through them.
    /// </summary>
    private static void PlaceWallSides(List<PlacedSprite> sprites, Vector2 position, StaticSprite sprite, int x, int y,
        in IntermediateMap map)
    {
        if (!map.IsBelowRoof(x, y))
        {
            return;
        }

        // The images of wall ends start two pixels further in.
        const float inset = 2f / PixelsPerUnit;
        Quad left = new(new Vector3(position.X + inset, position.Y, WallHeight), new Vector3(0f, TileSize, 0f),
            new Vector3(0f, 0f, -WallHeight));

        if (!map.IsBelowRoof(x - 1, y))
        {
            sprites.Add(new PlacedSprite(sprite, left));
        }

        if (!map.IsBelowRoof(x + 1, y))
        {
            Vector3 toRight = new(TileSize - (2f * inset), 0f, 0f);
            sprites.Add(new PlacedSprite(sprite, left with { Origin = left.Origin + toRight }));
        }
    }

    /// <summary>
    ///     Retrieves the next available valid position, if one exists. Valid Positions are initially randomized, and the exact
    ///     specifics of the Position (e.g. if they are rooms) depend on the <see cref="IMapGenerator" /> used to generate the
    ///     Map
    /// </summary>
    /// <param name="validPosition">
    ///     When the method returns, contains the next valid position if available.
    /// </param>
    /// <returns>
    ///     <c>true</c> if a valid position was retrieved; otherwise <c>false</c>.
    /// </returns>
    public bool NextValidPosition(out Vector3 validPosition)
    {
        try
        {
            validPosition = this.validPositions[this.validPositionsIndex];
            this.validPositionsIndex += 1;
            return true;
        }
        catch (ArgumentOutOfRangeException)
        {
            validPosition = default;
            return false;
        }
    }

    /// <summary>
    ///     Iterates over all chunks within the current world bounds and attempts to
    ///     spawn entities at random non-wall tile positions.
    /// </summary>
    /// <param name="world">The world that contains the map's chunks.</param>
    /// <param name="spawnOdds">
    ///     The inverse probability of spawning an entity at a given tile. A value of N
    ///     means a 1-in-N chance per eligible tile.
    /// </param>
    /// <param name="spawnEntity">
    ///     A factory function that creates an <see cref="Entity" /> for the given
    ///     position.
    /// </param>
    /// <param name="spawnOnPaths">Whether path tiles are eligible too.</param>
    /// <remarks>
    ///     Only tiles that are not walls or stairs are considered for spawning. Each tile is
    ///     evaluated independently and there is no upper limit on the total number
    ///     of entities spawned.
    ///     <para>
    ///         The provided position represents the center of the tile.
    ///         The factory function may offset the position by up to ±<c>TileSize</c>
    ///         to place the entity within the tile bounds.
    ///     </para>
    /// </remarks>
    public readonly void SpawnEntitiesRandomlyOnMap(World world, int spawnOdds, Func<Vector3, Entity> spawnEntity,
        bool spawnOnPaths = true)
    {
        Random rng = Random.Shared;

        for (int mcY = this.CurrentWorldBounds.Down; mcY <= this.CurrentWorldBounds.Up; mcY++)
        for (int mcX = this.CurrentWorldBounds.Left; mcX <= this.CurrentWorldBounds.Right; mcX++)
        {
            for (int mtY = 0; mtY < ChunkSize; mtY++)
            for (int mtX = 0; mtX < ChunkSize; mtX++)
            {
                Vector2i tile = (new Vector2i(mcX, mcY) * ChunkSize) + new Vector2i(mtX, mtY);
                Vector2 center = (tile.ToVector2() + new Vector2(0.5f)) * TileSize;

                if (this.IsWallAt(world, center) || this.IsStairsAt(world, center) ||
                    (!spawnOnPaths && this.IsPathAt(world, center)))
                {
                    continue;
                }

                if (rng.Next(spawnOdds) == 0)
                {
                    spawnEntity(new Vector3(center));
                }
            }
        }
    }
}