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

public class EntityCollisionDetectSystem : BaseSystem
{
    private static readonly Query ProjectileQuery = new QueryBuilder()
        .With<Projectile>()
        .With<EntityCollisionBehavior>()
        .With<Transform>()
        .Build();

    private static readonly Query EnemyQuery = new QueryBuilder()
        .With<Enemy>().With<EntityStats>().Build();

    public override void Run(World world)
    {
        ref DeltaTime dt = ref world.GetResource<DeltaTime>();

        foreach (Entity e in ProjectileQuery.AsEnumerator(world))
        {
            EntityHandle projectile = world.Handle(e);

            Vector3 projectilePos = projectile.Get<Transform>().Position;
            ref EntityCollisionBehavior collisionBehavior = ref projectile.Get<EntityCollisionBehavior>();
            ref Projectile projectileInfo = ref projectile.Get<Projectile>();

            if (projectile.Has<CollisionCooldown>())
            {
                projectile.Get<CollisionCooldown>().RemainingTime -= dt;
                if (projectile.Get<CollisionCooldown>().RemainingTime <= 0f)
                {
                    projectile.Commands.Remove<CollisionCooldown>();
                }
                else
                {
                    continue;
                }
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
}