using Engine.Ecs;
using Engine.Ecs.Systems;

using Unnamed.Components.General;
using Unnamed.Components.Map;
using Unnamed.Resources;

namespace Unnamed.Systems;

public sealed partial class LifespanSystem : BaseSystem
{
    [ForEach]
    private static void Update(ref Lifespan lifespan, EntityHandle e, [Resource] in DeltaTime dt)
    {
        lifespan.Current += dt;
        if (lifespan.Current > lifespan.Max)
        {
            e.Commands.Add<MarkedToDestroy>();
        }
    }
}