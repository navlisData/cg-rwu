using engine.Control;

using Engine.Ecs;
using Engine.Ecs.Querying;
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
public sealed class PlayerActionSystem : BaseSystem
{
    private static readonly Query PlayerQuery = new QueryBuilder().With<Player>().Build();

    public override void Run(World world)
    {
        if (!PlayerQuery.TrySingle(world, out Entity player))
        {
            return;
        }

        ref PlayerActionState state = ref world.Get<PlayerActionState>(player);
        if (state.CurrentAction is { } action)
        {
            world.Get<AlignedCharacter>(player).ActionIndex = (byte)action;
        }

        world.GetResource<ActionControlHandler<PlayerAction>>().Sync(
            ref state.CurrentAction,
            ref state.RemainingTime,
            world.GetResource<DeltaTime>());
    }
}
