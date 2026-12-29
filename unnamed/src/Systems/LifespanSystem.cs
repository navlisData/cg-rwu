using Engine.Ecs;
using Engine.Ecs.Systems;

using unnamed.Components.General;
using unnamed.Components.Map;
using unnamed.Resources;

namespace unnamed.systems;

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