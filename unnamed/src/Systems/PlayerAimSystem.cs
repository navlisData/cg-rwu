using engine.Control;

using Engine.Ecs;
using Engine.Ecs.Systems;

using unnamed.Components.Rendering;
using unnamed.Components.Tags;
using unnamed.Enums;
using unnamed.Resources;
using unnamed.Utils;

namespace unnamed.Systems;

/// <summary>
///     Turns the player towards the mouse.
/// </summary>
public sealed partial class PlayerAimSystem : BaseSystem
{
    [ForEach]
    [With<Player>]
    private static void Update(ref AlignedCharacter character, [Resource] in Input<GameAction> input,
        [Resource] in WindowSize windowSize)
    {
        character.CharacterDirection =
            input.MousePosition.Get8WayDirectionFromPosition(windowSize, character.CharacterDirection);
    }
}
