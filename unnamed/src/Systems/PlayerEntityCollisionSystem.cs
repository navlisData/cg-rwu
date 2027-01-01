using Engine.Control;

using Engine.Ecs;
using Engine.Ecs.Querying;
using Engine.Ecs.Systems;

using Engine.Rendering;

using Engine.TextureProcessing;

using OpenTK.Mathematics;

using Unnamed.Components.General;
using Unnamed.Components.Map;
using Unnamed.Components.Physics;
using Unnamed.Components.Rendering;
using Unnamed.Components.Tags;
using Unnamed.Enums;
using Unnamed.GameMap;
using Unnamed.Texture;

namespace Unnamed.Systems;

public sealed partial class PlayerEntityCollisionSystem : BaseSystem
{
    private static readonly Query Query = new QueryBuilder()
        .With<CanCollideWithPlayer>()
        .With<Transform>()
        .Without<MarkedToDestroy>()
        .Build();

    [ForEach]
    [With<Player>]
    private static void Update(EntityHandle player, WorldView world, [Resource] in AssetStore assetStore,
        [Resource] in ActionControlHandler<EnemyAction> actionHandler)
    {
        foreach (Entity e in Query.AsEnumerator(world))
        {
            Collide(in actionHandler, in assetStore, player, world.Handle(e));
        }
    }

    private static void Collide(in ActionControlHandler<EnemyAction> actionHandlerEntityHandle,
        in AssetStore assetStore, EntityHandle player, EntityHandle e)
    {
        Vector3 distance = player.Get<Transform>().Position - e.Get<Transform>().Position;
        float collisionRange = e.Get<CanCollideWithPlayer>().Range;
        if (distance.Xy.LengthFast > collisionRange || Map.FloorAt(distance.Z) != 0)
        {
            return;
        }

        player.Commands.Add(new Collided { CollidedWith = e.ToEntity() });

        if (e.Has<Enemy>())
        {
            EnemyCollision(e, in assetStore, in actionHandlerEntityHandle);
        }
        else
        {
            e.Commands.Add(new Collided { CollidedWith = player.ToEntity() });
        }
    }

    private static void EnemyCollision(EntityHandle enemyHandle, in AssetStore assetStore,
        in ActionControlHandler<EnemyAction> actionHandler)
    {
        ref EnemyActionState enemyState = ref enemyHandle.Get<EnemyActionState>();
        ref NonDirectionalCharacter nonDirectionalCharacter = ref enemyHandle.Get<NonDirectionalCharacter>();

        //TODO: Check if this makes sense to be hardcoded here
        AnimationClip clip = assetStore.Get(GameAssets.Enemy.Slime1.Attack);
        EnemyAction currentState = actionHandler.TryUpdateAction(
            ref enemyState.CurrentAction,
            ref enemyState.RemainingTime,
            EnemyAction.Attack,
            clip.AnimationDuration(),
            out bool success
        );

        if (success)
        {
            ref Transform transform = ref enemyHandle.Get<Transform>();
            transform.Scale *= 1.3f;

            enemyHandle.Commands
                .Add(new DoAttack())
                .Add(new MarkedToDestroy { RemainingLifetime = clip.AnimationDuration() })
                .Remove<Follows>()
                .Remove<Velocity>();
        }

        nonDirectionalCharacter.ActionIndex = (byte)currentState;
    }
}