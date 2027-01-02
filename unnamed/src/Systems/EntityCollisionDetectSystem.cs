using Engine;
using Engine.Ecs;
using Engine.Ecs.Querying;
using Engine.Ecs.Systems;

using Engine.Rendering;

using OpenTK.Mathematics;

using Unnamed.Components.General;
using Unnamed.Components.Map;
using Unnamed.Components.Physics;
using Unnamed.Components.Tags;
using Unnamed.GameMap;
using Unnamed.Prefabs;
using Unnamed.Resources;
using Unnamed.Utils.Health;

namespace Unnamed.Systems;

public sealed partial class EntityCollisionDetectSystem : BaseSystem
{
    private static readonly Query EnemyQuery = new QueryBuilder()
        .With<Enemy>().With<EntityStats>().Build();

    [ForEach]
    private static void Update(in Projectile projectileInfo, in EntityCollisionBehavior collisionBehavior,
        in Transform transform, EntityHandle projectile, WorldView world, [Resource] in Time time)
    {
        Vector3 projectilePos = transform.Position;

        if (projectile.Has<CollisionCooldown>())
        {
            ref CollisionCooldown cooldown = ref projectile.Get<CollisionCooldown>();
            cooldown.RemainingTime -= time.Delta;
            if (cooldown.RemainingTime > 0f)
            {
                return;
            }

            projectile.Commands.Remove<CollisionCooldown>();
        }

        foreach (Entity enemy in EnemyQuery.AsEnumerator(world))
        {
            EntityHandle enemyHandle = world.Handle(enemy);

            Vector3 distance = enemyHandle.Get<Transform>().Position - projectilePos;

            if (!(distance.Xy.LengthFast <= 1f) || Map.FloorAt(distance.Z) != 0)
            {
                continue;
            }

            if (collisionBehavior.Explode())
            {
                PrefabFactory.CreateExplosion(world, projectilePos, projectileInfo.ExplosionAnimation);
            }

            if (collisionBehavior.DestroySelf())
            {
                projectile.Commands.Add(new MarkedToDestroy());
            }
            else
            {
                projectile.Commands.Add(new CollisionCooldown(0.5f));
            }

            enemyHandle.Commands.Add(new Collided());
            enemyHandle.AddDamage(projectileInfo.Damage);
        }
    }
}