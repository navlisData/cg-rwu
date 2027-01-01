using Engine.Ecs;
using Engine.Ecs.Systems;
using Engine.Rendering;

using OpenTK.Mathematics;

using Unnamed.Components.Rendering;
using Unnamed.GameMap;

namespace Unnamed.Systems;

public sealed partial class TrailSystem : BaseSystem
{
    [ForEach]
    private static void Update(ref Trail trail, in Transform transform, WorldView world,
        [Resource] in Particles particles, [Resource] in Map map)
    {
        Vector3 position = transform.Position;
        trail.LastPrint ??= position;

        Vector2 step = position.Xy - trail.LastPrint.Value.Xy;
        if (step.Length < trail.Spacing)
        {
            return;
        }

        trail.LastPrint = position;
        trail.SideOffset = -trail.SideOffset;

        // A bit of a hack, but flat prints would disappear into the slope.
        if (map.IsStairsAt(world, position.Xy))
        {
            return;
        }

        Vector3 side = new(step.PerpendicularLeft.Normalized() * trail.SideOffset);
        particles.Burst(trail.Effect, position + side, trail.ParticlesPerPrint);
    }
}