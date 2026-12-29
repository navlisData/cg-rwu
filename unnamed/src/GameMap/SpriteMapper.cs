using System.Diagnostics;

using Engine.TextureProcessing;

using Unnamed.Enums;
using Unnamed.Texture;

namespace Unnamed.GameMap;

public sealed class SpriteMapper(AssetStore assetStore)
{
    private readonly Random rng = Random.Shared;

    internal (StaticSprite ground, StaticSprite? overlay, TileShape shape) MapToSprite(int x, int y,
        in IntermediateMap map)
    {
        TileFlags tile = map[x, y];
        StaticSprite sprite;
        StaticSprite? overlay = null;
        TileShape shape = TileShape.Floor;

        if (tile.IsWalkable())
        {
            sprite = this.GetSprite(GameAssets.MapTiles.Grass);

            if (map.IsWallBottomCenterOf(x, y))
            {
                overlay = this.GetWallTop(x, y, in map);
                sprite = this.GetSprite(GameAssets.MapTiles.Grass);
                shape = TileShape.Roof;
            }
            else if (tile.IsPath())
            {
                sprite = this.GetSprite(GameAssets.MapTiles.Pathway);
            }
        }
        else
        {
            (sprite, overlay, shape) = this.GetWall(x, y, in map);
        }

        return (sprite, overlay, shape);
    }

    /// <summary>
    ///     Returns an image of the ground, without any walls that cover it.
    /// </summary>
    internal StaticSprite GetGround(TileFlags tile)
    {
        return this.GetSprite(tile.IsPath() ? GameAssets.MapTiles.Pathway : GameAssets.MapTiles.Grass);
    }

    internal StaticSprite GetArch()
    {
        return this.GetSprite(GameAssets.Structures.Arch);
    }

    internal StaticSprite GetStairs()
    {
        return this.GetSprite(GameAssets.Structures.Stairs);
    }

    private (StaticSprite, StaticSprite?, TileShape) GetWall(int x, int y, in IntermediateMap map)
    {
        if (!map.IsWallTopCenterOf(x, y) && !map.IsWallBottomCenterOf(x, y))
        {
            PrintDebug(x, y, 1, "OneHighWall", in map);
            return (this.GetSprite(GameAssets.WallTiles.Illegal), null, TileShape.Floor);
        }

        if (!map.IsWallLeftOf(x, y) && !map.IsWallRightOf(x, y))
        {
            PrintDebug(x, y, 1, "SingleWallColumn", in map);
            return (this.GetSprite(GameAssets.WallTiles.Illegal), null, TileShape.Floor);
        }

        StaticSprite under = this.GetSprite(GameAssets.MapTiles.Grass);

        if (!map.IsWallBottomCenterOf(x, y))
        {
            if (map.IsWallLeftOf(x, y))
            {
                if (map.IsWallRightOf(x, y))
                {
                    if (map.IsWallBottomLeftOf(x, y))
                    {
                        return (under, this.GetSprite(GameAssets.WallTiles.WallTileBaseLeftInner), TileShape.WallBase);
                    }

                    return (under, this.GetSprite(GameAssets.WallTiles.WallTileBaseCenter), TileShape.WallBase);
                }

                return (under, this.GetSprite(GameAssets.WallTiles.WallTileBaseRight), TileShape.WallBase);
            }

            if (map.IsWallRightOf(x, y))
            {
                return (under, this.GetSprite(GameAssets.WallTiles.WallTileBaseLeft), TileShape.WallBase);
            }
        }

        if (!map.IsWallBottomBottomCenterOf(x, y))
        {
            if (map.IsWallBottomLeftOf(x, y))
            {
                if (map.IsWallBottomRightOf(x, y))
                {
                    if (map.IsWallBottomBottomLeftOf(x, y))
                    {
                        return (under, this.GetSprite(GameAssets.WallTiles.WallTileTopLeftInner), TileShape.WallUpper);
                    }

                    return (under, this.GetSprite(GameAssets.WallTiles.WallTileTopCenter), TileShape.WallUpper);
                }

                return (under, this.GetSprite(GameAssets.WallTiles.WallTileTopRight), TileShape.WallUpper);
            }

            if (map.IsWallBottomRightOf(x, y))
            {
                return (under, this.GetSprite(GameAssets.WallTiles.WallTileTopLeft), TileShape.WallUpper);
            }
        }

        if (!map.IsWallLeftOf(x, y) || !map.IsWallBottomLeftOf(x, y))
        {
            if (map.IsWallBottomLeftOf(x, y))
            {
                return (under, this.GetSprite(GameAssets.WallTiles.WallFrameOuterCornerBottomRight), TileShape.Roof);
            }

            return (under, this.GetSprite(GameAssets.WallTiles.WallFrameLeft), TileShape.Roof);
        }

        if (!map.IsWallRightOf(x, y) || !map.IsWallBottomRightOf(x, y))
        {
            if (map.IsWallBottomRightOf(x, y))
            {
                return (under, this.GetSprite(GameAssets.WallTiles.WallFrameOuterCornerBottomLeft), TileShape.Roof);
            }

            return (under, this.GetSprite(GameAssets.WallTiles.WallFrameRight), TileShape.Roof);
        }

        if (!map.IsWallBottomBottomLeftOf(x, y))
        {
            return (under, this.GetSprite(GameAssets.WallTiles.WallFrameOuterCornerTopRight), TileShape.Roof);
        }

        if (!map.IsWallBottomBottomRightOf(x, y))
        {
            return (under, this.GetSprite(GameAssets.WallTiles.WallFrameOuterCornerTopLeft), TileShape.Roof);
        }

        return (under, this.GetSprite(GameAssets.WallTiles.WallFrameCenter), TileShape.Roof);
    }

    private StaticSprite GetWallTop(int x, int y, in IntermediateMap map)
    {
        if (map.IsWallBottomRightOf(x, y))
        {
            return map.IsWallBottomLeftOf(x, y)
                ? this.GetSprite(GameAssets.WallTiles.WallFrameTopCenter)
                : this.GetSprite(GameAssets.WallTiles.WallFrameTopLeft);
        }

        if (map.IsWallBottomLeftOf(x, y))
        {
            return this.GetSprite(GameAssets.WallTiles.WallFrameTopRight);
        }

        if (map.IsWallRightOf(x, y))
        {
            return map.IsWallLeftOf(x, y)
                ? this.GetSprite(GameAssets.WallTiles.WallFrameTopCenter)
                : this.GetSprite(GameAssets.WallTiles.WallFrameTopLeft);
        }

        if (map.IsWallLeftOf(x, y))
        {
            return this.GetSprite(GameAssets.WallTiles.WallFrameTopRight);
        }

        PrintDebug(x, y, 1, "SingleWallColumn", in map);
        return this.GetSprite(GameAssets.WallTiles.Illegal);
    }

    private StaticSprite GetSprite(AssetRef<SpriteSet> key)
    {
        SpriteSet set = assetStore.Get(key);
        return set[this.rng.Next(set.Count)];
    }

    private StaticSprite GetSprite(AssetRef<StaticSprite> key)
    {
        return assetStore.Get(key);
    }

    [Conditional("DEBUG")]
    private static void PrintDebug(int x, int y, int radius, string context, in IntermediateMap map)
    {
        Console.WriteLine($"Mapgen Error ({context}) at {x}, {y}");
        for (int yi = y + radius; yi >= y - radius; yi -= 1)
        {
            for (int xi = x - radius; xi <= x + radius; xi += 1)
            {
                try
                {
                    Console.Write($"{(int)map[xi, yi]} ");
                }
                catch
                {
                    Console.WriteLine("X");
                }
            }

            Console.WriteLine();
        }
    }
}