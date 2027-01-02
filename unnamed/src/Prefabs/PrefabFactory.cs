using Engine.Ecs;

using Engine.Rendering;

using Engine.TextureProcessing;

using OpenTK.Mathematics;

using Unnamed.Components.General;
using Unnamed.Components.Map;
using Unnamed.Components.Physics;
using Unnamed.Components.Rendering;
using Unnamed.Components.Tags;
using Unnamed.Components.UI;
using Unnamed.Enums;
using Unnamed.GameMap;
using Unnamed.Texture;
using Unnamed.Utils;
using Unnamed.Utils.Health;

namespace Unnamed.Prefabs;

public static class PrefabFactory
{
    public static Entity CreatePlayer(World world, Vector3 startPos, NavigationGraph graph)
    {
        ref AssetStore assetStore = ref world.GetResource<AssetStore>();

        return world.Create()
            .Add(new Player())
            .Add(new Velocity())
            .Add(new Transform { Position = startPos, Size = new Vector2(1f, 1f), Scale = 5f })
            .Add(new Sprite(assetStore.FirstAnimationFrame(GameAssets.Player.Run.South)))
            .Add(new AlignedCharacter
            {
                CharacterDirection = CharacterDirection.South,
                CharacterType = CharacterType.Player
            })
            .Add(new Character())
            .Add(new PlayerActionState())
            .Add(new EntityStats(10, 16) { MaxAttackCooldown = 1f })
            .Add(new PathsToHere(graph))
            .Add(new Trail
            {
                Effect = ParticleEffects.Footprint,
                ParticlesPerPrint = 1,
                Spacing = 1.2f,
                SideOffset = 0.35f
            })
            .ToEntity();
    }

    /// <summary>
    ///     Creates all hearts that the owner can ever have. The ones that are not needed yet stay hidden.
    /// </summary>
    public static void CreateHearts(World world, Entity owner)
    {
        const int gap = 8;
        const int margin = 10;

        StaticSprite frame = world.GetResource<AssetStore>().Get(GameAssets.Hearts.Empty);
        Vector2 size = new(frame.RectPx.Width, frame.RectPx.Height);

        int count = HeartStatusUtil.RequiredSlots(world.Get<EntityStats>(owner).AbsoluteMaxHealthUnits);
        for (int i = 0; i < count; i++)
        {
            world.Create()
                .Add(new Heart { Owner = owner, Index = i })
                .Add(new Hidden())
                .Add(new Sprite(frame))
                .Add(new UiTransform
                {
                    Anchor = UiAnchor.TopLeft,
                    Offset = new Vector2(margin + (i * (size.X + gap)), margin),
                    Size = size,
                    ScaleMode = UiScaleMode.Uniform
                });
        }
    }

    public static Entity CreateEnemy(World world, Vector3 startPos, Entity target, int level)
    {
        ref AssetStore assetStore = ref world.GetResource<AssetStore>();

        return world.Create()
            .Add(new Transform { Position = startPos, Size = new Vector2(1f, 1f), Scale = 3 })
            .Add(new Sprite(assetStore.FirstAnimationFrame(GameAssets.Enemy.Slime1.Idle)))
            .Add(new NonDirectionalCharacter { CharacterType = CharacterType.Enemy })
            .Add(new Character())
            .Add(new CanCollideWithPlayer { Range = 2f })
            .Add(new Enemy())
            .Add(new Follows { Target = target, FollowRadius = 15 + (level * 2.5f), Speed = 2f + (0.5f * level) })
            .Add(new EnemyActionState())
            .Add(new Trail { Effect = ParticleEffects.SlimeTrail, ParticlesPerPrint = 2, Spacing = 0.8f })
            .Add(new EntityStats(20 * level * 5, 20 + (level * 5)))
            .ToEntity();
    }

    public static Entity CreateLevelText(World world, int level)
    {
        ref AssetStore assetStore = ref world.GetResource<AssetStore>();

        return world.Create()
            .Add(new Text($"Level: {level}", assetStore.Get(GameAssets.Fonts.Medium), Color4.White, Pivot.TopLeft))
            .Add(new UiTransform
            {
                Anchor = UiAnchor.TopLeft,
                Offset = new Vector2(10f, 32f),
                ScaleMode = UiScaleMode.Uniform
            })
            .ToEntity();
    }

    public static Entity CreateScoreText(World world)
    {
        ref AssetStore assetStore = ref world.GetResource<AssetStore>();

        return world.Create()
            .Add(new ScoreDisplay())
            .Add(new Text("", assetStore.Get(GameAssets.Fonts.Medium), Color4.White, Pivot.TopRight))
            .Add(new UiTransform
            {
                Anchor = UiAnchor.TopRight,
                Offset = new Vector2(-10f, 10f),
                ScaleMode = UiScaleMode.Uniform
            })
            .ToEntity();
    }

    public static Entity CreateMessage(World world, string text, Color4 color)
    {
        ref AssetStore assetStore = ref world.GetResource<AssetStore>();

        return world.Create()
            .Add(new Text(text, assetStore.Get(GameAssets.Fonts.Large), color, Pivot.Center,
                TextAlignment.Center))
            .Add(new UiTransform { Anchor = UiAnchor.Center, ScaleMode = UiScaleMode.Uniform })
            .ToEntity();
    }

    public static Entity CreateBullet(WorldView world, Vector3 startPos, Velocity velocity, float rotation)
    {
        ref AssetStore assetStore = ref world.GetResource<AssetStore>();

        return world.Commands.Create()
            .Add(new Transform { Position = startPos, Size = new Vector2(2f, 1f), Scale = 2.4f, Rotation = rotation })
            .Add(new AnimatedSprite(0, null, assetStore.Get(GameAssets.Projectile.Fireball), 0, Pivot.Center))
            .Add(velocity)
            .Add(new Projectile
            {
                Damage = 8,
                ExplosionAnimation = GameAssets.Explosion.BulletExplosion,
                ExplosionRadius = 1
            })
            .Add(EntityCollisionBehavior.DestroySelf | EntityCollisionBehavior.Explode)
            .ToEntity();
    }

    public static Entity CreateCrosshair(World world)
    {
        ref AssetStore assetStore = ref world.GetResource<AssetStore>();

        return world.Create()
            .Add(new SetPositionToMouse())
            .Add(new UiTransform { Size = new Vector2(30f, 30f) })
            .Add(new Sprite(assetStore.Get(GameAssets.Crosshair.Simple)))
            .ToEntity();
    }

    public static Entity CreateDrop(WorldView world, DropType dropType, Vector3 position,
        Entity player)
    {
        ref AssetStore assetStore = ref world.GetResource<AssetStore>();
        StaticSprite frame = assetStore.Get(dropType.GetAsset());
        Transform transform = new() { Position = position, Size = new Vector2(1f, 1f), Scale = 1.5f };

        EntityCommands drop = world.Commands.Create()
            .Add(dropType)
            .Add(new PulseAnimation(transform, 1.45f, 1.65f, 0.8f))
            .Add(new CanCollideWithPlayer { Range = 0.5f })
            .Add(new Follows { Target = player, Speed = 8f, FollowRadius = 8 })
            .Add(transform)
            .Add(new Sprite(frame));

        drop.AddDefaultDropComponent(dropType);
        return drop.ToEntity();
    }

    public static Entity CreateExplosion(WorldView world, Vector3 position, AssetRef<AnimationClip> animationClip)
    {
        ref AssetStore assetStore = ref world.GetResource<AssetStore>();

        return world.Commands.Create()
            .Add(new Transform { Position = position, Size = new Vector2(1f, 1f), Scale = 5f })
            .Add(new Projectile())
            .Add(new MarkedToDestroy { RemainingLifetime = assetStore.Get(animationClip).AnimationDuration() })
            .Add(new AnimatedSprite(0, assetStore.Get(animationClip), null, 0, Pivot.Center))
            .ToEntity();
    }

    public static Entity CreatePortal(World world, Vector3 pos)
    {
        ref AssetStore assetStore = ref world.GetResource<AssetStore>();
        StaticSprite sprite = assetStore.Get(GameAssets.Props.Portal);
        SpriteSet runes = assetStore.Get(GameAssets.Props.PortalRunes);
        Entity[] lights = new Entity[runes.Count];

        const float scale = 16f;
        Vector2 pixelSize = new(scale / sprite.RectPx.Width, scale / sprite.RectPx.Height);

        // Where the runes are engraved, in pixels from the center of the portal. Getting this correct was a lot of fun.
        ReadOnlySpan<Vector2> slots = [(0.5f, 30.5f), (39.5f, 3.5f), (0.5f, -23.5f), (-38.5f, 3.5f)];

        // The runes have to be created after the portal to be drawn on top of it.
        Entity portal = world.Create()
            .Add(new Transform { Position = pos, Size = new Vector2(1f, 1f), Scale = scale })
            .Add(new Sprite(sprite, isFlat: true))
            .Add(new TriggerStageEnd { Range = 4f, TimeRequired = 4f, Lights = lights })
            .ToEntity();

        for (int i = 0; i < lights.Length; i += 1)
        {
            lights[i] = world.Create()
                .Add(new Transform
                {
                    Position = pos + new Vector3(slots[i] * pixelSize),
                    Size = new Vector2(runes[i].RectPx.Width, runes[i].RectPx.Height) * pixelSize,
                    Scale = 1f
                })
                .Add(new Sprite(runes[i], new Color4(108, 207, 227, 0), isFlat: true))
                .Add(new ParticleEmitter(ParticleEffects.RuneGlow, 0f))
                .ToEntity();
        }

        return portal;
    }

    public static Entity CreateMapDeco(World world, Vector3 pos, Vector2 size, StaticSprite asset)
    {
        return world.Create()
            .Add(new Transform { Position = pos, Size = size, Scale = 2f })
            .Add(new Sprite(asset, isFlat: true))
            .ToEntity();
    }
}