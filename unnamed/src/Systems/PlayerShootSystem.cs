using engine.Control;

using Engine.Ecs;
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
public sealed partial class PlayerShootSystem : BaseSystem
{
    private const float BulletSpeed = 7.5f;

    [ForEach]
    [With<Player>]
    private static void Update(ref EntityStats stats, ref PlayerActionState state, in Transform transform, WorldView world,
        [Resource] in Input<GameAction> input, [Resource] in Events<GameAction> actions,
        [Resource] in ActionControlHandler<PlayerAction> actionHandler, [Resource] in AssetStore assetStore,
        [Resource] in Camera2D camera, [Resource] in DeltaTime dt)
    {
        stats.AttackCooldown -= dt;

        if (!actions.Contains(GameAction.Shoot) || stats.AttackCooldown > 0f)
        {
            return;
        }

        AnimationClip clip = assetStore.Get(GameAssets.Player.Attack.East);
        actionHandler.TryUpdateAction(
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

        Vector3 position = transform.Position;
        Vector2 target = camera.ScreenToGround(input.MousePosition);
        Vector2 direction = Vector2.NormalizeFast(target - position.Xy);

        PrefabFactory.CreateBullet(world, position + new Vector3(0f, 0f, 2f),
            new Velocity(direction, BulletSpeed), MathF.Atan2(direction.Y, direction.X));
        stats.AttackCooldown = stats.MaxAttackCooldown;

#if DEBUG
        Console.WriteLine($"Clicked at {target} (Global Coords)");
#endif
    }
}
