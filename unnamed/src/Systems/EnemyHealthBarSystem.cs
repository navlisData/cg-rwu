using Engine.Ecs;
using Engine.Ecs.Querying;
using Engine.Ecs.Systems;

using engine.Rendering;

using OpenTK.Mathematics;

using unnamed.Components.General;
using unnamed.Components.Physics;
using unnamed.Components.Tags;

namespace unnamed.Systems;

/// <summary>
///     Shows the health of enemies while they are moving.
/// </summary>
public sealed partial class EnemyHealthBarSystem : BaseSystem
{
    private static readonly Color4 Green = new(0.20f, 0.85f, 0.25f, 0.95f);
    private static readonly Color4 Orange = new(0.95f, 0.85f, 0.15f, 0.95f);
    private static readonly Color4 Red = new(0.90f, 0.20f, 0.20f, 0.95f);

    [ForEach]
    [With<Enemy>]
    private static void Update(in EntityStats stats, EntityHandle e)
    {
        if (!e.Has<Velocity>())
        {
            e.Commands.Remove<Gauge>();
            return;
        }

        float health = (float)stats.Hitpoints / stats.MaxHealthUnits;
        Color4 color = health switch
        {
            > 0.6f => Green,
            > 0.3f => Orange,
            _ => Red
        };

        e.Commands.Add(new Gauge { Fill = health, Color = color });
    }
}
