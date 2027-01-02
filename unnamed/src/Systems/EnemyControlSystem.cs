using Engine;
using Engine.Control;

using Engine.Ecs;
using Engine.Ecs.Systems;

using Unnamed.Components.General;
using Unnamed.Components.Physics;
using Unnamed.Components.Rendering;
using Unnamed.Components.Tags;
using Unnamed.Enums;
using Unnamed.Resources;

namespace Unnamed.Systems;

public sealed partial class EnemyControlSystem : BaseSystem
{
    [ForEach]
    [With<Enemy>]
    private static void Update(ref NonDirectionalCharacter nonDirectionalCharacter, ref EnemyActionState enemyState,
        EntityHandle e, [Resource] in Time time, [Resource] in ActionControlHandler<EnemyAction> actionHandler)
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
            time.Delta);
    }
}