using Engine.Ecs.Systems;

using Engine.Rendering;

using Unnamed.Components.Physics;

namespace Unnamed.Systems;

public sealed partial class PathfindingSystem : BaseSystem
{
    [ForEach]
    private static void Update(in Transform transform, ref PathsToHere paths)
    {
        paths.MoveTo(transform.Position.Xy);
    }
}