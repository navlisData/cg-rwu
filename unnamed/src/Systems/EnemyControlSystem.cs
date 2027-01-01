using engine.Control;

using Engine.Ecs;
using Engine.Ecs.Systems;

using unnamed.Components.General;
using unnamed.Components.Physics;
using unnamed.Components.Rendering;
using unnamed.Components.Tags;
using unnamed.Enums;
using unnamed.Resources;

namespace unnamed.systems;

public sealed partial class EnemyControlSystem : BaseSystem
{
    [ForEach]
    [With<Enemy>]
    private static void Update(ref NonDirectionalCharacter nonDirectionalCharacter, ref EnemyActionState enemyState,
        EntityHandle e, [Resource] in DeltaTime dt, [Resource] in ActionControlHandler<EnemyAction> actionHandler)
    {
        EnemyAction action = e.Has<Velocity>()
            ? EnemyAction.Move
            : EnemyAction.Idle;

        EnemyAction currentState = actionHandler.TryUpdateAction(
            ref enemyState.CurrentAction,
            ref enemyState.RemainingTime,
            action,
            out bool _
        );

        nonDirectionalCharacter.ActionIndex = (byte)currentState;
        actionHandler.Sync(
            ref enemyState.CurrentAction,
            ref enemyState.RemainingTime,
            dt);
    }
}