using engine.Control;

using Engine.Ecs;
using Engine.Ecs.Systems;

using unnamed.Components.General;
using unnamed.Components.Rendering;
using unnamed.Components.Tags;
using unnamed.Enums;
using unnamed.Resources;

namespace unnamed.Systems;

/// <summary>
///     Shows the player's current action and ends it when its time is up.
/// </summary>
public sealed partial class PlayerActionSystem : BaseSystem
{
    [ForEach]
    [With<Player>]
    private static void Update(ref PlayerActionState state, ref AlignedCharacter character,
        [Resource] in ActionControlHandler<PlayerAction> actionHandler, [Resource] in DeltaTime dt)
    {
        if (state.CurrentAction is { } action)
        {
            character.ActionIndex = (byte)action;
        }

        actionHandler.Sync(
            ref state.CurrentAction,
            ref state.RemainingTime,
            dt);
    }
}
