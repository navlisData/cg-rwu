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
public sealed class EnemyHealthBarSystem : BaseSystem
{
    private static readonly Query Query = new QueryBuilder()
        .With<Enemy>()
        .With<EntityStats>()
        .Build();

    private static readonly Color4 Green = new(0.20f, 0.85f, 0.25f, 0.95f);
    private static readonly Color4 Orange = new(0.95f, 0.85f, 0.15f, 0.95f);
    private static readonly Color4 Red = new(0.90f, 0.20f, 0.20f, 0.95f);

    public override void Run(World world)
    {
        foreach (Entity e in Query.AsEnumerator(world))
        {
            if (!world.Has<Velocity>(e))
            {
                world.Commands.On(e).Remove<Gauge>();
                continue;
            }

            ref EntityStats stats = ref world.Get<EntityStats>(e);
            float health = (float)stats.Hitpoints / stats.MaxHealthUnits;
            Color4 color = health switch
            {
                > 0.6f => Green,
                > 0.3f => Orange,
                _ => Red
            };

            world.Commands.On(e).Add(new Gauge { Fill = health, Color = color });
        }
    }
}
