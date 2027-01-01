using System.Drawing;

using Engine.TextureProcessing;

using OpenTK.Mathematics;

using Unnamed.Enums;

namespace Unnamed.Texture;

public static class GameSprites
{
    public static void Init(AssetStore assetStore)
    {
        InitPlayerSprites(assetStore);
        InitEnemySprites(assetStore);
        InitProjectileSprites(assetStore);
        InitExplosionSprites(assetStore);
        InitMapTiles(assetStore);
        InitWallTiles(assetStore);
        InitStructures(assetStore);
        InitCrosshair(assetStore);
        InitCrosshair2(assetStore);
        InitPlayerHearts(assetStore);
        InitDrops(assetStore);
        InitMapDecoration(assetStore);
        InitProps(assetStore);
        InitFallback(assetStore);
    }

    private static void InitPlayerSprites(AssetStore assetStore)
    {
        SpriteSheet playerSpriteSheet =
            assetStore.LoadSpriteSheet(Path.Combine(AppContext.BaseDirectory, "Assets", "player_sheet.png"));

        /* Run Sprites */
        TextureGrid runNorthTextureGrid = new(32, 36, 0, 636);
        TextureGrid runNorthEastTextureGrid = new(32, 35, 0, 1068);
        TextureGrid runEastTextureGrid = new(32, 35, 0, 923);
        TextureGrid runSouthEastTextureGrid = new(32, 35, 0, 779);
        TextureGrid runSouthTextureGrid = new(32, 34, 0, 60);
        TextureGrid runSouthWestTextureGrid = new(32, 35, 0, 203);
        TextureGrid runWestTextureGrid = new(32, 35, 0, 347);
        TextureGrid runNorthWestTextureGrid = new(32, 35, 0, 492);

        /* Attack Sprites */
        TextureGrid attackNorthTextureGrid = new(32, 35, 0, 683);
        TextureGrid attackNorthEastTextureGrid = new(32, 35, 0, 1115);
        TextureGrid attackEastTextureGrid = new(32, 35, 0, 971);
        TextureGrid attackSouthEastTextureGrid = new(32, 36, 0, 826);
        TextureGrid attackSouthTextureGrid = new(32, 35, 0, 107);
        TextureGrid attackSouthWestTextureGrid = new(32, 36, 0, 250);
        TextureGrid attackWestTextureGrid = new(32, 35, 0, 395);
        TextureGrid attackNorthWestTextureGrid = new(32, 35, 0, 539);

        /* Idle Sprites */
        TextureGrid idleNorthTextureGrid = new(32, 35, 0, 587);
        TextureGrid idleNorthEastTextureGrid = new(32, 35, 0, 1019);
        TextureGrid idleEastTextureGrid = new(32, 35, 0, 875);
        TextureGrid idleSouthEastTextureGrid = new(32, 36, 0, 730);
        TextureGrid idleSouthTextureGrid = new(32, 35, 0, 11);
        TextureGrid idleSouthWestTextureGrid = new(32, 36, 0, 154);
        TextureGrid idleWestTextureGrid = new(32, 35, 0, 299);
        TextureGrid idleNorthWestTextureGrid = new(32, 35, 0, 443);

        List<(AssetRef<AnimationClip> Clip, TextureGrid Grid, bool loop, byte priority, float fps)> playerClips =
            [
                // Run
                (GameAssets.Player.Run.North, runNorthTextureGrid, true, PlayerAction.Move.Priority(), 7f),
                (GameAssets.Player.Run.NorthEast, runNorthEastTextureGrid, true, PlayerAction.Move.Priority(), 7f),
                (GameAssets.Player.Run.East, runEastTextureGrid, true, PlayerAction.Move.Priority(), 7f),
                (GameAssets.Player.Run.SouthEast, runSouthEastTextureGrid, true, PlayerAction.Move.Priority(), 7f),
                (GameAssets.Player.Run.South, runSouthTextureGrid, true, PlayerAction.Move.Priority(), 7f),
                (GameAssets.Player.Run.SouthWest, runSouthWestTextureGrid, true, PlayerAction.Move.Priority(), 7f),
                (GameAssets.Player.Run.West, runWestTextureGrid, true, PlayerAction.Move.Priority(), 7f),
                (GameAssets.Player.Run.NorthWest, runNorthWestTextureGrid, true, PlayerAction.Move.Priority(), 7f),
                // Attack
                (GameAssets.Player.Attack.North, attackNorthTextureGrid, false, PlayerAction.Shoot.Priority(), 12f),
                (GameAssets.Player.Attack.NorthEast, attackNorthEastTextureGrid, false, PlayerAction.Shoot.Priority(),
                    12f),
                (GameAssets.Player.Attack.East, attackEastTextureGrid, false, PlayerAction.Shoot.Priority(), 12f),
                (GameAssets.Player.Attack.SouthEast, attackSouthEastTextureGrid, false, PlayerAction.Shoot.Priority(),
                    12f),
                (GameAssets.Player.Attack.South, attackSouthTextureGrid, false, PlayerAction.Shoot.Priority(), 12f),
                (GameAssets.Player.Attack.SouthWest, attackSouthWestTextureGrid, false, PlayerAction.Shoot.Priority(),
                    12f),
                (GameAssets.Player.Attack.West, attackWestTextureGrid, false, PlayerAction.Shoot.Priority(), 12f),
                (GameAssets.Player.Attack.NorthWest, attackNorthWestTextureGrid, false, PlayerAction.Shoot.Priority(),
                    12f),
                // Idle
                (GameAssets.Player.Idle.North, idleNorthTextureGrid, true, PlayerAction.Idle.Priority(), 7f),
                (GameAssets.Player.Idle.NorthEast, idleNorthEastTextureGrid, true, PlayerAction.Idle.Priority(), 7f),
                (GameAssets.Player.Idle.East, idleEastTextureGrid, true, PlayerAction.Idle.Priority(), 7f),
                (GameAssets.Player.Idle.SouthEast, idleSouthEastTextureGrid, true, PlayerAction.Idle.Priority(), 7f),
                (GameAssets.Player.Idle.South, idleSouthTextureGrid, true, PlayerAction.Idle.Priority(), 7f),
                (GameAssets.Player.Idle.SouthWest, idleSouthWestTextureGrid, true, PlayerAction.Idle.Priority(), 7f),
                (GameAssets.Player.Idle.West, idleWestTextureGrid, true, PlayerAction.Idle.Priority(), 7f),
                (GameAssets.Player.Idle.NorthWest, idleNorthWestTextureGrid, true, PlayerAction.Idle.Priority(), 7f)
            ];

        foreach ((AssetRef<AnimationClip> clip, TextureGrid grid, bool loop, byte priority, float fps) in playerClips)
        {
            AnimationClip animation = SpriteSlicer.ClipFromGrid(playerSpriteSheet, grid, 6, fps,
                Pivot.BottomCenter,
                priority, loop);
            assetStore.Register(clip, animation);
        }
    }

    private static void InitEnemySprites(AssetStore assetStore)
    {
        Vector2 enemyPivot = Pivot.BottomCenter;
        SpriteSheet enemySpriteSheet =
            assetStore.LoadSpriteSheet(Path.Combine(AppContext.BaseDirectory, "Assets", "slime_enemy.png"));

        TextureGrid enemyMoveTextureGrid = new(16, 16, GapX: 4);
        AnimationClip moveAnimation =
            SpriteSlicer.ClipFromGrid(enemySpriteSheet, enemyMoveTextureGrid, 7, 5f, enemyPivot);
        assetStore.Register(GameAssets.Enemy.Slime1.Move, moveAnimation);

        TextureGrid enemyAttackTextureGrid = new(18, 19, 0, 20, 2);
        AnimationClip attackAnimation =
            SpriteSlicer.ClipFromGrid(enemySpriteSheet, enemyAttackTextureGrid, 7, 12f, enemyPivot, loop: false);
        assetStore.Register(GameAssets.Enemy.Slime1.Attack, attackAnimation);

        TextureGrid enemyIdleTextureGrid = new(16, 14, 0, 40, 4);
        AnimationClip idleAnimation =
            SpriteSlicer.ClipFromGrid(enemySpriteSheet, enemyIdleTextureGrid, 6, 5f, enemyPivot);
        assetStore.Register(GameAssets.Enemy.Slime1.Idle, idleAnimation);

        TextureGrid enemyDamageTextureGrid = new(14, 16, 0, 55, 1);
        AnimationClip damageAnimation =
            SpriteSlicer.ClipFromGrid(enemySpriteSheet, enemyDamageTextureGrid, 4, 15f, enemyPivot, loop: false);
        assetStore.Register(GameAssets.Enemy.Slime1.Damage, damageAnimation);
    }

    private static void InitProjectileSprites(AssetStore assetStore)
    {
        SpriteSheet projectileSpriteSheet =
            assetStore.LoadSpriteSheet(Path.Combine(AppContext.BaseDirectory, "Assets", "fireball.png"),
                isTranslucent: true);

        TextureGrid projectileTextureGrid = new(64, 32, 0, 16);
        AnimationClip idleAnimation =
            SpriteSlicer.ClipFromGrid(projectileSpriteSheet, projectileTextureGrid, 8, 24f, Pivot.Center);
        assetStore.Register(GameAssets.Projectile.Fireball, idleAnimation);
    }

    private static void InitExplosionSprites(AssetStore assetStore)
    {
        SpriteSheet explosionSpriteSheet =
            assetStore.LoadSpriteSheet(Path.Combine(AppContext.BaseDirectory, "Assets", "explosion.png"),
                isTranslucent: true);

        TextureGrid explosionTextureGrid = new(64, 64);
        AnimationClip explosionAnimation =
            SpriteSlicer.ClipFromGrid(explosionSpriteSheet, explosionTextureGrid, 44, 60f, Pivot.Center,
                loop: false);
        assetStore.Register(GameAssets.Explosion.BulletExplosion, explosionAnimation);
    }

    private static void InitMapTiles(AssetStore assetStore)
    {
        Vector2 pivot = Pivot.BottomLeft;
        SpriteSheet mapTileSpriteSheet =
            assetStore.LoadSpriteSheet(Path.Combine(AppContext.BaseDirectory, "Assets", "floor.png"));

        TextureGrid flowerTextureGrid = new(32, 32, 128, Rows: 4);
        SpriteSet flowerTiles = SpriteSlicer.FromGrid(pivot, mapTileSpriteSheet, flowerTextureGrid);
        assetStore.Register(GameAssets.MapTiles.Flowers, flowerTiles);

        TextureGrid pathwayTextureGrid = new(32, 32, 0, 128, Rows: 4);
        SpriteSet pathwayTiles = SpriteSlicer.FromGrid(pivot, mapTileSpriteSheet, pathwayTextureGrid);
        assetStore.Register(GameAssets.MapTiles.Pathway, pathwayTiles);

        TextureGrid grassTextureGrid = new(32, 32, Rows: 4, Columns: 4);
        SpriteSet grassTiles = SpriteSlicer.FromGrid(pivot, mapTileSpriteSheet, grassTextureGrid);
        assetStore.Register(GameAssets.MapTiles.Grass, grassTiles);
    }

    private static void InitStructures(AssetStore assetStore)
    {
        SpriteSheet structureSpriteSheet =
            assetStore.LoadSpriteSheet(Path.Combine(AppContext.BaseDirectory, "Assets", "structures.png"));

        assetStore.Register(GameAssets.Structures.Stairs,
            SpriteSlicer.FromRect(structureSpriteSheet, new Rectangle(32, 32, 64, 96), Pivot.BottomLeft));
        assetStore.Register(GameAssets.Structures.Arch,
            SpriteSlicer.FromRect(structureSpriteSheet, new Rectangle(416, 128, 64, 64), Pivot.BottomLeft));
    }

    private static void InitWallTiles(AssetStore assetStore)
    {
        Vector2 pivot = Pivot.BottomLeft;
        SpriteSheet wallTileSpriteSheet =
            assetStore.LoadSpriteSheet(Path.Combine(AppContext.BaseDirectory, "Assets", "walls.png"));

        assetStore.Register(GameAssets.WallTiles.Illegal,
            SpriteSlicer.FromRect(wallTileSpriteSheet, new Rectangle(0, 0, 32, 32), pivot));

        assetStore.Register(GameAssets.WallTiles.WallFrameTopLeft,
            SpriteSlicer.FromRect(wallTileSpriteSheet, new Rectangle(32, 32, 32, 32), pivot));
        assetStore.Register(GameAssets.WallTiles.WallFrameTopCenter,
            SpriteSlicer.FromRect(wallTileSpriteSheet, new Rectangle(64, 32, 32, 32), pivot));
        assetStore.Register(GameAssets.WallTiles.WallFrameTopRight,
            SpriteSlicer.FromRect(wallTileSpriteSheet, new Rectangle(96, 32, 32, 32), pivot));
        assetStore.Register(GameAssets.WallTiles.WallFrameLeft,
            SpriteSlicer.FromRect(wallTileSpriteSheet, new Rectangle(32, 64, 32, 32), pivot));
        assetStore.Register(GameAssets.WallTiles.WallFrameCenter,
            SpriteSlicer.FromRect(wallTileSpriteSheet, new Rectangle(64, 64, 32, 32), pivot));
        assetStore.Register(GameAssets.WallTiles.WallFrameRight,
            SpriteSlicer.FromRect(wallTileSpriteSheet, new Rectangle(96, 64, 32, 32), pivot));
        assetStore.Register(GameAssets.WallTiles.WallFrameOuterCornerTopLeft,
            SpriteSlicer.FromRect(wallTileSpriteSheet, new Rectangle(128, 32, 32, 32), pivot));
        assetStore.Register(GameAssets.WallTiles.WallFrameOuterCornerTopRight,
            SpriteSlicer.FromRect(wallTileSpriteSheet, new Rectangle(256, 32, 32, 32), pivot));
        assetStore.Register(GameAssets.WallTiles.WallFrameOuterCornerBottomLeft,
            SpriteSlicer.FromRect(wallTileSpriteSheet, new Rectangle(128, 128, 32, 32), pivot));
        assetStore.Register(GameAssets.WallTiles.WallFrameOuterCornerBottomRight,
            SpriteSlicer.FromRect(wallTileSpriteSheet, new Rectangle(256, 128, 32, 32), pivot));

        assetStore.Register(GameAssets.WallTiles.WallTileTopLeft,
            SpriteSlicer.FromRect(wallTileSpriteSheet, new Rectangle(32, 96, 32, 32), pivot));
        assetStore.Register(GameAssets.WallTiles.WallTileTopCenter,
            SpriteSlicer.FromRect(wallTileSpriteSheet, new Rectangle(64, 96, 32, 32), pivot));
        assetStore.Register(GameAssets.WallTiles.WallTileTopRight,
            SpriteSlicer.FromRect(wallTileSpriteSheet, new Rectangle(96, 96, 32, 32), pivot));
        assetStore.Register(GameAssets.WallTiles.WallTileBaseLeft,
            SpriteSlicer.FromRect(wallTileSpriteSheet, new Rectangle(32, 128, 32, 32), pivot));
        assetStore.Register(GameAssets.WallTiles.WallTileBaseCenter,
            SpriteSlicer.FromRect(wallTileSpriteSheet, new Rectangle(64, 128, 32, 32), pivot));
        assetStore.Register(GameAssets.WallTiles.WallTileBaseRight,
            SpriteSlicer.FromRect(wallTileSpriteSheet, new Rectangle(96, 128, 32, 32), pivot));
        assetStore.Register(GameAssets.WallTiles.WallTileTopLeftInner,
            SpriteSlicer.FromRect(wallTileSpriteSheet, new Rectangle(160, 32, 32, 32), pivot));
        assetStore.Register(GameAssets.WallTiles.WallTileBaseLeftInner,
            SpriteSlicer.FromRect(wallTileSpriteSheet, new Rectangle(160, 64, 32, 32), pivot));
    }

    private static void InitCrosshair(AssetStore assetStore)
    {
        SpriteSheet crossHair =
            assetStore.LoadSpriteSheet(Path.Combine(AppContext.BaseDirectory, "Assets", "crosshair.png"));
        assetStore.Register(GameAssets.Crosshair.Simple,
            SpriteSlicer.FromRect(crossHair, new Rectangle(0, 0, 64, 64), Pivot.Center));
    }

    private static void InitCrosshair2(AssetStore assetStore)
    {
        SpriteSheet crossHair =
            assetStore.LoadSpriteSheet(Path.Combine(AppContext.BaseDirectory, "Assets", "crosshair2.png"));
        assetStore.Register(GameAssets.Crosshair.ParticleCloud,
            SpriteSlicer.FromRect(crossHair, new Rectangle(0, 0, 64, 64), Pivot.Center));
    }

    private static void InitDrops(AssetStore assetStore)
    {
        SpriteSheet dropsSpritesheet =
            assetStore.LoadSpriteSheet(Path.Combine(AppContext.BaseDirectory, "Assets", "drops.png"));

        assetStore.Register(GameAssets.Drops.RedHeart,
            SpriteSlicer.FromRect(dropsSpritesheet, new Rectangle(1, 2, 14, 13), Pivot.Center));

        assetStore.Register(GameAssets.Drops.BlueHeart,
            SpriteSlicer.FromRect(dropsSpritesheet, new Rectangle(1, 34, 14, 13), Pivot.Center));
    }

    private static void InitPlayerHearts(AssetStore assetStore)
    {
        Vector2 pivot = Pivot.TopLeft;
        SpriteSheet heartSpritesheet =
            assetStore.LoadSpriteSheet(Path.Combine(AppContext.BaseDirectory, "Assets", "hearts.png"));

        assetStore.Register(GameAssets.Hearts.Full,
            SpriteSlicer.FromRect(heartSpritesheet, new Rectangle(0, 0, 19, 18), pivot));

        assetStore.Register(GameAssets.Hearts.Half,
            SpriteSlicer.FromRect(heartSpritesheet, new Rectangle(22, 0, 19, 18), pivot));

        assetStore.Register(GameAssets.Hearts.Empty,
            SpriteSlicer.FromRect(heartSpritesheet, new Rectangle(44, 0, 19, 18), pivot));
    }

    private static void InitMapDecoration(AssetStore assetStore)
    {
        Vector2 pivot = Pivot.Center;
        SpriteSheet plantsSpritesheet =
            assetStore.LoadSpriteSheet(Path.Combine(AppContext.BaseDirectory, "Assets", "plants.png"));

        TextureGrid grassTextureGrid = new(32, 32, 0, 384, Rows: 4, Columns: 4);
        SpriteSet grassTiles = SpriteSlicer.FromGrid(pivot, plantsSpritesheet, grassTextureGrid);
        assetStore.Register(GameAssets.MapDecoration.Grass, grassTiles);

        SpriteSheet propsSpritesheet =
            assetStore.LoadSpriteSheet(Path.Combine(AppContext.BaseDirectory, "Assets", "props.png"));

        TextureGrid bushTextureGrid = new(64, 64, 14, 177, Columns: 4);
        SpriteSet bushTiles = SpriteSlicer.FromGrid(pivot, plantsSpritesheet, bushTextureGrid);
        assetStore.Register(GameAssets.MapDecoration.Bushes, bushTiles);

        TextureGrid stoneTextureGrid = new(32, 32, 0, 480, Columns: 2);
        SpriteSet stoneTiles = SpriteSlicer.FromGrid(pivot, propsSpritesheet, stoneTextureGrid);
        assetStore.Register(GameAssets.MapDecoration.SmallStones, stoneTiles);

        TextureGrid brickTextureGrid = new(32, 32, 224, 480, Columns: 3);
        SpriteSet brickTiles = SpriteSlicer.FromGrid(pivot, propsSpritesheet, brickTextureGrid);
        assetStore.Register(GameAssets.MapDecoration.Bricks, brickTiles);
    }

    private static void InitProps(AssetStore assetStore)
    {
        SpriteSheet propsSpritesheet =
            assetStore.LoadSpriteSheet(Path.Combine(AppContext.BaseDirectory, "Assets", "props.png"));

        assetStore.Register(GameAssets.Props.Portal,
            SpriteSlicer.FromRect(propsSpritesheet, new Rectangle(353, 269, 94, 72), Pivot.Center));

        TextureGrid runeTextureGrid = new(5, 5, 330, 266, 2, 2, 2, 2);
        assetStore.Register(GameAssets.Props.PortalRunes,
            SpriteSlicer.FromGrid(Pivot.Center, propsSpritesheet, runeTextureGrid, [1, 3, 2, 0]));
    }

    private static void InitFallback(AssetStore assetStore)
    {
        SpriteSheet fallback =
            assetStore.LoadSpriteSheet(Path.Combine(AppContext.BaseDirectory, "Assets", "fallback.png"));
        assetStore.Register(GameAssets.FallBack.Default,
            SpriteSlicer.FromRect(fallback, new Rectangle(0, 0, 1, 1), Pivot.Center));
    }
}