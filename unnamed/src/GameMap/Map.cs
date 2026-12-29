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

    private readonly Dictionary<Vector2i, Entity> chunks = new();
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
    ///     Returns the chunk entity for the given chunk position if it exists.
    /// </summary>
    public readonly Entity? GetChunk(Vector2i chunkPos)
    {
        if (this.chunks.TryGetValue(chunkPos, out Entity chunk))
        {
            return chunk;
        }

        return null;
    }

    /// <summary>
    ///     Destroys a chunk and its ECS entity, freeing its resources.
    /// </summary>
    public void RemoveChunk(World world, Vector2i chunkPos)
    {
        if (this.chunks.Remove(chunkPos, out Entity chunk))
        {
            world.DestroyEntity(chunk);
        }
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
    ///     Returns <c>true</c> if the tile at the position is a path else <c>false</c>.
    /// </summary>
    public readonly bool IsPathAt(WorldView world, Vector2 position)
    {
        Tile? tile = this.GetTileAt(world, position);

        return !tile.HasValue || tile.Value.Flags.IsPath();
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
    public void GenerateMap(World world, IMapGenerator mapGenerator, SpriteMapper spriteMapper, Vector2i minChunk,
        Vector2i maxChunk)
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

                tileGrid.Tiles[tx + (ty * ChunkSize)] = new Tile(flags);

                (StaticSprite ground, StaticSprite? overlay, TileShape shape) = spriteMapper.MapToSprite(x, y, map);
                Vector2i tile = (chunkPos * ChunkSize) + new Vector2i(tx, ty);
                Vector2 position = tile.ToVector2() * TileSize;

                // Characters can walk here and are hidden by the wall in front.
                bool isObstacle = shape == TileShape.Roof && flags.IsWalkable();
                if (isObstacle)
                {
                    Quad floor = Quad.Flat(new Vector3(position), new Vector2(TileSize));
                    sprites.Add(new PlacedSprite(spriteMapper.GetGround(flags), floor));
                }

                PlaceTile(sprites, position, ground, overlay, shape, isObstacle);
                PlaceWallSides(sprites, position, ground, x, y, map);
            }

            world.Add(chunk, new SpriteGroup([.. sprites]));
        }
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
            TileShape.WallUpper => Quad.Standing(corner, size).TowardsViewer(TileSize),
            _ => floor.TowardsViewer(0.01f)
        }, isObstacle));
    }

    /// <summary>
    ///     Closes the left and right ends of walls. They are never visible, but light must not shine through them.
    /// </summary>
    private static void PlaceWallSides(List<PlacedSprite> sprites, Vector2 position, StaticSprite sprite, int x, int y,
        in IntermediateMap map)
    {
        if (!IsBelowRoof(x, y, map))
        {
            return;
        }

        // The images of wall ends start two pixels further in.
        const float inset = 2f / PixelsPerUnit;
        Quad left = new(new Vector3(position.X + inset, position.Y, WallHeight), new Vector3(0f, TileSize, 0f),
            new Vector3(0f, 0f, -WallHeight));

        if (!IsBelowRoof(x - 1, y, map))
        {
            sprites.Add(new PlacedSprite(sprite, left));
        }

        if (!IsBelowRoof(x + 1, y, map))
        {
            Vector3 toRight = new(TileSize - (2f * inset), 0f, 0f);
            sprites.Add(new PlacedSprite(sprite, left with { Origin = left.Origin + toRight }));
        }

        return;

        // The tile furthest back in a wall is not raised, because the roof in front hides it.
        static bool IsBelowRoof(int x, int y, in IntermediateMap map)
        {
            return map[x, y].IsWall() && map.IsWallTopCenterOf(x, y);
        }
    }

    /// <summary>
    ///     Retrieves the next available valid position, if one exists. Valid Positions are initially randomized, and the exact
    ///     specifics of the Position (e.g. if they are rooms) depend on the <see cref="MapGenerator" /> used to generate the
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
    /// <param name="spawnOdds">
    ///     The inverse probability of spawning an entity at a given tile. A value of N
    ///     means a 1-in-N chance per eligible tile.
    /// </param>
    /// <param name="spawnEntity">
    ///     A factory function that creates an <see cref="Entity" /> for the given
    ///     position.
    /// </param>
    /// <remarks>
    ///     Only tiles that are not walls are considered for spawning. Each tile is
    ///     evaluated independently and there is no upper limit on the total number
    ///     of entities spawned.
    ///     <para>
    ///         The provided position represents the center of the tile.
    ///         The factory function may offset the position by up to ±<c>TileSize</c>
    ///         to place the entity within the tile bounds.
    ///     </para>
    /// </remarks>
    public void SpawnEntitiesRandomlyOnMap(World world, int spawnOdds, Func<Vector3, Entity> spawnEntity,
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

                if (this.IsWallAt(world, center) || (!spawnOnPaths && this.IsPathAt(world, center)))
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