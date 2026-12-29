using engine.Control;

using Engine.Ecs;
using Engine.Ecs.Querying;
using Engine.Ecs.Systems;

using engine.Rendering;

using engine.TextureProcessing;

using OpenTK.Mathematics;

using unnamed.Components.General;
using unnamed.Components.Physics;
using unnamed.Components.Tags;
using unnamed.Enums;
using unnamed.Prefabs;
using unnamed.Resources;
using unnamed.Texture;

namespace unnamed.Systems;

/// <summary>
///     Shoots at the mouse position.
/// </summary>
public sealed class PlayerShootSystem : BaseSystem
{
    private const float BulletSpeed = 7.5f;

    private static readonly Query PlayerQuery = new QueryBuilder().With<Player>().Build();

    public override void Run(World world)
    {
        if (!PlayerQuery.TrySingle(world, out Entity player))
        {
            return;
        }

        ref EntityStats stats = ref world.Get<EntityStats>(player);
        stats.AttackCooldown -= world.GetResource<DeltaTime>();

        if (!world.GetResource<Events<GameAction>>().Contains(GameAction.Shoot) || stats.AttackCooldown > 0f)
        {
            return;
        }

        AnimationClip clip = world.GetResource<AssetStore>().Get(GameAssets.Player.Attack.East);
        ref PlayerActionState state = ref world.Get<PlayerActionState>(player);
        world.GetResource<ActionControlHandler<PlayerAction>>().TryUpdateAction(
            ref state.CurrentAction,
            ref state.RemainingTime,
            PlayerAction.Shoot,
            clip.AnimationDuration(),
            out bool success
        );

        if (!success)
        {
            return;
        }

        Vector3 position = world.Get<Transform>(player).Position;
        Vector2 target = world.GetResource<Camera2D>()
            .ScreenToGround(world.GetResource<Input<GameAction>>().MousePosition);
        Vector2 direction = Vector2.NormalizeFast(target - position.Xy);

        PrefabFactory.CreateBullet(world, position + new Vector3(0f, 0f, 2f),
            new Velocity(direction, BulletSpeed), MathF.Atan2(direction.Y, direction.X));
        stats.AttackCooldown = stats.MaxAttackCooldown;

#if DEBUG
        Console.WriteLine($"Clicked at {target} (Global Coords)");
#endif
    }
}
