using Engine;
using Engine.Control;

using Engine.Ecs;
using Engine.Ecs.Systems;

using Unnamed.Components.General;
using Unnamed.Components.Rendering;
using Unnamed.Components.Tags;
using Unnamed.Enums;
using Unnamed.Resources;

namespace Unnamed.Systems;

/// <summary>
///     Shows the player's current action and ends it when its time is up.
/// </summary>
public sealed partial class PlayerActionSystem : BaseSystem
{
    [ForEach]
    [With<Player>]
    private static void Update(ref PlayerActionState state, ref AlignedCharacter character,
        [Resource] in ActionControlHandler<PlayerAction> actionHandler, [Resource] in Time time)
    {
        if (state.CurrentAction is { } action)
        {
            character.ActionIndex = (byte)action;
        }

        actionHandler.Sync(
            ref state.CurrentAction,
            ref state.RemainingTime,
            time.Delta);
    }
}