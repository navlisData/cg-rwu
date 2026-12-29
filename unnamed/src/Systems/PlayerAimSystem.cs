using engine.Control;

using Engine.Ecs;
using Engine.Ecs.Systems;
using Engine.Ecs.Querying;

using unnamed.Components.Rendering;
using unnamed.Components.Tags;
using unnamed.Enums;
using unnamed.Resources;
using unnamed.Utils;

namespace unnamed.Systems;

/// <summary>
///     Turns the player towards the mouse.
/// </summary>
public sealed class PlayerAimSystem : BaseSystem
{
    private static readonly Query PlayerQuery = new QueryBuilder().With<Player>().Build();

    public override void Run(World world)
    {
        if (!PlayerQuery.TrySingle(world, out Entity player))
        {
            return;
        }

        ref AlignedCharacter character = ref world.Get<AlignedCharacter>(player);
        character.CharacterDirection = world.GetResource<Input<GameAction>>().MousePosition
            .Get8WayDirectionFromPosition(world.GetResource<WindowSize>(), character.CharacterDirection);
    }
}
