using Engine.Ecs;
using Engine.Ecs.Querying;
using Engine.Ecs.Systems;

using engine.Rendering;

using OpenTK.Mathematics;

using unnamed.Components.General;
using unnamed.Components.Map;
using unnamed.Components.Physics;
using unnamed.Components.Tags;
using unnamed.Prefabs;
using unnamed.Resources;
using unnamed.Utils.Health;

namespace unnamed.systems;

public partial class EntityCollisionDetectSystem : BaseSystem
{
    private static readonly Query EnemyQuery = new QueryBuilder()
        .With<Enemy>().With<EntityStats>().Build();

    [ForEach]
    private static void Update(in Projectile projectileInfo, in EntityCollisionBehavior collisionBehavior,
        in Transform transform, EntityHandle projectile, WorldView world, [Resource] in DeltaTime dt)
    {
        Vector3 projectilePos = transform.Position;

        if (projectile.Has<CollisionCooldown>())
        {
            ref CollisionCooldown cooldown = ref projectile.Get<CollisionCooldown>();
            cooldown.RemainingTime -= dt;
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

            if (!(distance.Xy.LengthFast <= 1f))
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
