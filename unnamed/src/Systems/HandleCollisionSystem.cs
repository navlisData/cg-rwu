using System.Diagnostics;

using Engine.Control;
using Engine.Ecs;
using Engine.Ecs.Querying;
using Engine.Ecs.State;
using Engine.Ecs.Systems;
using Engine.Rendering;
using Engine.TextureProcessing;

using OpenTK.Mathematics;

using Unnamed.Components.Drops;
using Unnamed.Components.General;
using Unnamed.Components.Map;
using Unnamed.Components.Physics;
using Unnamed.Components.Rendering;
using Unnamed.Components.Tags;
using Unnamed.Enums;
using Unnamed.Resources;
using Unnamed.Texture;
using Unnamed.Utils;
using Unnamed.Utils.Health;
using Unnamed.Utils.Loot;

namespace Unnamed.Systems;

public sealed partial class HandleCollisionSystem : BaseSystem
{
    private static readonly Query PlayerQuery = new QueryBuilder()
        .With<Player>()
        .Build();

    [ForEach]
    private static void Update(in Collided collided, EntityHandle e, WorldView world, [Resource] in DeltaTime dt,
        [Resource] in ActionControlHandler<EnemyAction> actionHandler, [Resource] in AssetStore assetStore,
        [Resource] ref State<GameState> gameState)
    {
        try
        {
            if (e.Has<Enemy>())
            {
                Debug.Assert(e.Has<EnemyActionState>());
                Debug.Assert(e.Has<NonDirectionalCharacter>());
                Debug.Assert(e.Has<EntityStats>());

                ref EntityStats stats = ref e.Get<EntityStats>();
                ref EnemyActionState enemyState = ref e.Get<EnemyActionState>();
                ref NonDirectionalCharacter nonDirectionalCharacter = ref e.Get<NonDirectionalCharacter>();

                if (stats.Hitpoints <= 0)
                {
                    e.Commands.Add(new MarkedToDestroy()).Add(LootTableProvider.SlimeLootTable);

                    if (PlayerQuery.TrySingle(world, out Entity player))
                    {
                        world.IncreasePlayerScore(player, stats.ScoreReward);
                    }
                }
                else
                {
                    AnimationClip clip = assetStore.Get(GameAssets.Enemy.Slime1.Damage);
                    EnemyAction currentState = actionHandler.TryUpdateAction(
                        ref enemyState.CurrentAction,
                        ref enemyState.RemainingTime,
                        EnemyAction.Damage,
                        clip.AnimationDuration(),
                        out bool _
                    );
                    nonDirectionalCharacter.ActionIndex = (byte)currentState;

                    if (e.Has<Follows>() && !e.Has<Velocity>())
                    {
                        ref Follows follows = ref e.Get<Follows>();

                        if (PlayerQuery.TrySingle(world, out Entity player))
                        {
                            Vector3 distance = world.Get<Transform>(player).Position - e.Get<Transform>().Position;
                            follows.FollowRadius = distance.Xy.LengthFast;
                        }
                    }
                }
            }

            if (e.Has<Player>())
            {
                Debug.Assert(e.Has<EntityStats>());
                ref EntityStats stats = ref e.Get<EntityStats>();

                if (!world.IsAlive(collided.CollidedWith))
                {
                    e.Commands.Remove<Collided>();
                    return;
                }

                EntityHandle collidedEntityHandle = world.Handle(collided.CollidedWith);
                if (collidedEntityHandle.Has<DoAttack>())
                {
                    HandleAttack(e, ref stats, ref gameState);
                    return;
                }

                if (collidedEntityHandle.Has<DropType>())
                {
                    HandleDropPickup(e, collidedEntityHandle);
                    return;
                }
            }

            if (e.Has<TriggerStageEnd>())
            {
                HandleWinCountdown(e, dt, ref gameState, world);
            }
        }
        finally
        {
            e.Commands.Remove<Collided>();
        }
    }

    private static void HandleWinCountdown(EntityHandle handle, float dt, ref State<GameState> gameState,
        WorldView world)
    {
        ref TriggerStageEnd stageEnd = ref handle.Get<TriggerStageEnd>();
        ref Entity player = ref handle.Get<Collided>().CollidedWith;

        stageEnd.TimeRemaining -= dt;
        if (!(stageEnd.TimeRemaining <= 0))
        {
            return;
        }

        world.Commands.On(player).Add<Hidden>();
        gameState.QueueChange(GameState.Won);
    }

    private static void HandleAttack(EntityHandle playerHandle, ref EntityStats stats,
        ref State<GameState> gameState)
    {
        playerHandle.AddDamage(1);

        if (stats.Hitpoints <= 0)
        {
            gameState.QueueChange(GameState.Lost);
        }
    }

    private static void HandleDropPickup(EntityHandle playerHandle, EntityHandle collidedEntityHandle)
    {
        ref DropType type = ref collidedEntityHandle.Get<DropType>();

        switch (type)
        {
            case DropType.MaxHealthDrop:
                int deltaMaxUnits = collidedEntityHandle.Get<MaxHealthDrop>().MaxHealthDeltaUnits;
                playerHandle.AddMaxHealthUnits(deltaMaxUnits);
                break;
            case DropType.UpdateHealthDrop:
                int deltaUnits = collidedEntityHandle.Get<UpdateHealthDrop>().HealthDeltaUnits;
                playerHandle.AddHealthUnits(deltaUnits);
                break;
        }

        collidedEntityHandle.Commands.Add(new MarkedToDestroy());
    }
}