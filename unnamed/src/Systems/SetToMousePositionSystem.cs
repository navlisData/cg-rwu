using engine.Control;

using Engine.Ecs;
using Engine.Ecs.Querying;
using Engine.Ecs.Systems;

using engine.Rendering;

using unnamed.Components.Tags;
using unnamed.Enums;

namespace unnamed.systems;

public sealed class SetToMousePositionSystem()
    : EntitySetSystem<Input<GameAction>>(
        new QueryBuilder()
            .With<SetPositionToMouse>()
            .With<UiTransform>()
            .Build()
    )
{
    protected override void Update(ref Input<GameAction> input, EntityHandle e)
    {
        e.Get<UiTransform>().Offset = input.MousePosition;
    }
}