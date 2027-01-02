using Engine;
using Engine.Control;

using Engine.Ecs;
using Engine.Ecs.Systems;

using Unnamed.Components.Rendering;
using Unnamed.Components.Tags;
using Unnamed.Enums;
using Unnamed.Resources;
using Unnamed.Utils;

namespace Unnamed.Systems;

/// <summary>
///     Turns the player towards the mouse.
/// </summary>
public sealed partial class PlayerAimSystem : BaseSystem
{
    [ForEach]
    [With<Player>]
    private static void Update(ref AlignedCharacter character, [Resource] in Input<GameAction> input,
        [Resource] in Window window)
    {
        character.CharacterDirection =
            input.MousePosition.Get8WayDirectionFromPosition(window.Size, character.CharacterDirection);
    }
}