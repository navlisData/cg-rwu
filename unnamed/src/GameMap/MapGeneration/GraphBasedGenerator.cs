using System.Runtime.InteropServices;

using OpenTK.Mathematics;

using Unnamed.Enums;

namespace Unnamed.GameMap.MapGeneration;

public sealed class GraphBasedGenerator(Random rng) : IMapGenerator
{
    private const int ChunkSizeSquared = Map.ChunkSize * Map.ChunkSize;

    private const int RaisedAreaTries = 6;
    private const int WalkwayDepth = 3;

    /// Leaves enough space to walk past the stairs.
    private const int GroundAroundBlocks = 3;

    private readonly Random rng = rng;
    private readonly int roomMaxSize = 12;
    private readonly int roomMinSize = 6;

    private readonly float roomTriesPerChunk = 3;

    public List<Vector2i> GenerateMap(in IntermediateMap map)
    {
        List<Vector2i> positions;
        do
        {
            Fill(map, new Rect(0, 0, map.Width - 1, map.Height - 1), TileFlags.None);
            positions = this.Generate(map);
        } while (!new NavigationGraph(map, Vector2i.Zero).IsConnected());

        return positions;
    }

    private List<Vector2i> Generate(in IntermediateMap map)
    {
        List<Rect> occupied = [];
        List<Vector2i> centers = [];
        List<List<Rect>> raisedAreas = this.PlaceRaisedAreas(map, occupied);
        foreach (List<Rect> blocks in raisedAreas)
        {
            // Corridors have to lead to the ground around the blocks.
            centers.Add((blocks[0].Center.X, blocks[0].Y1 - 1));
        }

        List<Vector2i> rooms = this.PlaceRooms(map, occupied);
        centers.AddRange(rooms);
        centers.Sort((a, b) => a.X.CompareTo(b.X));
        for (int i = 1; i < centers.Count; i += 1)
        {
            this.CarveCorridor(map, centers[i - 1], centers[i]);
        }

        while (EraseIllegalWalls(in map)) { }

        // The portal is on a block without stairs, at the other end of the walkway.
        Vector2i portal = default;
        foreach (List<Rect> blocks in raisedAreas)
        {
            if (this.rng.Next(0, 2) == 0)
            {
                blocks.Reverse();
            }

            this.PlaceStairs(map, blocks[0]);
            portal = blocks[^1].Center;
        }

        this.rng.Shuffle(CollectionsMarshal.AsSpan(rooms));
        return [portal, .. rooms];
    }

    private List<Vector2i> PlaceRooms(in IntermediateMap map, List<Rect> occupied)
    {
        int roomTries = (int)(this.roomTriesPerChunk * map.Width * map.Height / ChunkSizeSquared);
        List<Vector2i> centers = [];

        for (int i = 0; i < roomTries; i += 1)
        {
            int w = this.rng.Next(this.roomMinSize, this.roomMaxSize + 1);
            int h = this.rng.Next(this.roomMinSize, this.roomMaxSize + 1);
            int x = this.rng.Next(1, map.Width - w);
            int y = this.rng.Next(1, map.Height - h);

            Rect room = new(x, y, w, h);
            if (Overlaps(room, occupied))
            {
                continue;
            }

            occupied.Add(room);
            centers.Add(room.Center);
            Fill(map, room, TileFlags.Walkable);
        }

        return centers;
    }

    /// <summary>
    ///     Builds rows of blocks that characters can walk on. They are surrounded by ground, so that the other walls
    ///     stay out of reach.
    /// </summary>
    /// <returns>The blocks of each row from left to right.</returns>
    private List<List<Rect>> PlaceRaisedAreas(in IntermediateMap map, List<Rect> occupied)
    {
        List<List<Rect>> areas = [];
        for (int i = 0; i < RaisedAreaTries; i += 1)
        {
            List<Rect> blocks = [];
            List<Rect> walkways = [];
            int x = 0;
            int blockCount = this.rng.Next(2, 4);
            for (int block = 0; block < blockCount; block += 1)
            {
                if (block > 0)
                {
                    int length = this.rng.Next(5, 9);
                    walkways.Add(new Rect(x, 0, length - 1, WalkwayDepth - 1));
                    x += length;
                }

                // An offset of one tile would leave a wall that is only one tile high.
                int below = this.rng.Next(0, 3);
                if (below == 1)
                {
                    below = 3;
                }

                // The portal needs four rows on top, and the last row at the back has no top.
                int above = this.rng.Next(2, 5);
                int width = this.rng.Next(7, 12);
                blocks.Add(new Rect(x, -below, width - 1, WalkwayDepth - 1 + below + above));
                x += width;
            }

            const int margin = GroundAroundBlocks + 1;
            Vector2i corner = new(
                this.rng.Next(margin, map.Width - margin - x),
                this.rng.Next(margin + 3, map.Height - margin - WalkwayDepth - 3));
            blocks = blocks.ConvertAll(r => r.Move(corner));
            walkways = walkways.ConvertAll(r => r.Move(corner));
            List<Rect> all = [.. blocks, .. walkways];
            if (all.Exists(r => Overlaps(r.Inflate(GroundAroundBlocks), occupied)))
            {
                continue;
            }

            foreach (Rect rect in all)
            {
                Rect ground = rect.Inflate(GroundAroundBlocks);
                Fill(map, ground, TileFlags.Walkable);
                occupied.Add(ground);
            }

            foreach (Rect rect in all)
            {
                Fill(map, rect, TileFlags.Roof);
            }

            foreach (Rect walkway in walkways)
            {
                Fill(map, new Rect(walkway.Center.X, walkway.Y1, 0, WalkwayDepth - 1),
                    TileFlags.Roof | TileFlags.Bridge | TileFlags.Path);
            }

            areas.Add(blocks);
        }

        return areas;
    }

    private void PlaceStairs(in IntermediateMap map, Rect block)
    {
        int x = this.rng.Next(block.X1 + 1, block.X2 - 1);
        Fill(map, new Rect(x, block.Y1 - 1, 1, 0), TileFlags.Walkable | TileFlags.Stairs);
    }

    private static bool Overlaps(Rect rect, List<Rect> occupied)
    {
        Rect inflated = rect.Inflate(2);
        return occupied.Exists(inflated.Intersects);
    }

    private static void Fill(in IntermediateMap map, Rect r, TileFlags tile)
    {
        for (int x = r.X1; x <= r.X2; x += 1)
        for (int y = r.Y1; y <= r.Y2; y += 1)
        {
            map[x, y] = tile;
        }
    }

    private void CarveCorridor(in IntermediateMap map, Vector2i a, Vector2i b)
    {
        if (this.rng.Next(0, 2) == 0)
        {
            CarveHorizontal(map, a.X, b.X, a.Y);
            CarveVertical(map, a.Y, b.Y, b.X);
        }
        else
        {
            CarveVertical(map, a.Y, b.Y, a.X);
            CarveHorizontal(map, a.X, b.X, b.Y);
        }
    }

    private static void CarveHorizontal(in IntermediateMap map, int x1, int x2, int y)
    {
        int min = Math.Min(x1, x2);
        int max = Math.Max(x1, x2);

        for (int x = min; x <= max; x += 1)
        {
            for (int dy = -1; dy <= 0; dy += 1)
            {
                int ny = y + dy;
                if (ny >= 0 && ny < map.Height && !map[x, ny].HasRoof())
                {
                    map[x, ny] = TileFlags.Walkable | TileFlags.Path;
                }
            }
        }
    }

    private static void CarveVertical(in IntermediateMap map, int y1, int y2, int x)
    {
        int min = Math.Min(y1, y2);
        int max = Math.Max(y1, y2);

        for (int y = min; y <= max; y += 1)
        {
            for (int dx = -1; dx <= 0; dx += 1)
            {
                int nx = x + dx;
                if (nx >= 0 && nx < map.Width && !map[nx, y].HasRoof())
                {
                    map[nx, y] = TileFlags.Walkable | TileFlags.Path;
                }
            }
        }
    }

    private static bool EraseIllegalWalls(in IntermediateMap map)
    {
        for (int y = 0; y < map.Height; y += 1)
        for (int x = 0; x < map.Width; x += 1)
        {
            if (map[x, y].IsWalkable()) { continue; }

            if ((!map.IsWallLeftOf(x, y) && !map.IsWallRightOf(x, y)) ||
                (!map.IsWallTopCenterOf(x, y) && !map.IsWallBottomCenterOf(x, y)) ||
                (!map.IsWallRightOf(x, y) && map.IsWallTopRightOf(x, y) && !map.IsWallBottomCenterOf(x, y)) ||
                (!map.IsWallLeftOf(x, y) && map.IsWallTopLeftOf(x, y) && !map.IsWallBottomCenterOf(x, y)))
            {
                map[x, y] = TileFlags.Walkable;
                return true;
            }
        }

        return false;
    }

    private sealed class Rect(int x, int y, int w, int h)
    {
        public readonly int X1 = x;
        public readonly int X2 = x + w;
        public readonly int Y1 = y;
        public readonly int Y2 = y + h;

        public Vector2i Center => ((this.X1 + this.X2) / 2, (this.Y1 + this.Y2) / 2);

        public Rect Move(Vector2i offset)
        {
            return new Rect(this.X1 + offset.X, this.Y1 + offset.Y, this.X2 - this.X1, this.Y2 - this.Y1);
        }

        public bool Intersects(Rect other)
        {
            return this.X1 <= other.X2 && this.X2 >= other.X1 && this.Y1 <= other.Y2 && this.Y2 >= other.Y1;
        }

        public Rect Inflate(int amount)
        {
            return new Rect(
                this.X1 - amount,
                this.Y1 - amount,
                this.X2 - this.X1 + (amount * 2),
                this.Y2 - this.Y1 + (amount * 2)
            );
        }
    }
}