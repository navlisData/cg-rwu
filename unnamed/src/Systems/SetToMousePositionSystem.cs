using Engine.Ecs;
using Engine.Ecs.Querying;
using Engine.Ecs.Systems;

using engine.Rendering;

using OpenTK.Windowing.GraphicsLibraryFramework;

using unnamed.Components.Tags;

namespace unnamed.systems;

public sealed class SetToMousePositionSystem(Func<MouseState> mouseProvider)
    : EntitySetSystem(
        new QueryBuilder()
            .With<SetPositionToMouse>()
            .With<UiTransform>()
            .Build()
    )
{
    private readonly Func<MouseState> mouseStateProvider =
        mouseProvider ?? throw new ArgumentNullException(nameof(mouseProvider));

    protected override void Update(EntityHandle e)
    {
        MouseState mouseState = this.mouseStateProvider();

        ref UiTransform transform = ref e.Get<UiTransform>();

        try
        {
            transform.Offset = mouseState.Position;
        }
        catch
        {
            // ignored, this will fail if the Window is not initialized yet
        }
    }
}