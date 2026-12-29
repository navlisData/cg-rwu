using engine.Control;

using Engine.Ecs;
using Engine.Ecs.Systems;

using engine.Rendering;

using unnamed.Components.Tags;
using unnamed.Enums;

namespace unnamed.systems;

public sealed partial class SetToMousePositionSystem : BaseSystem
{
    [ForEach]
    [With<SetPositionToMouse>]
    private static void Update(ref UiTransform transform, [Resource] in Input<GameAction> input)
    {
        transform.Offset = input.MousePosition;
    }
}
