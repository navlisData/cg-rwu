using Engine.Control;

using Engine.Ecs;
using Engine.Ecs.Systems;

using Engine.Rendering;

using Unnamed.Components.Tags;
using Unnamed.Enums;

namespace Unnamed.Systems;

public sealed partial class SetToMousePositionSystem : BaseSystem
{
    [ForEach]
    [With<SetPositionToMouse>]
    private static void Update(ref UiTransform transform, [Resource] in Input<GameAction> input)
    {
        transform.Offset = input.MousePosition;
    }
}