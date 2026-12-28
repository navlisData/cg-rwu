using Engine.Ecs;
using Engine.Ecs.Querying;
using Engine.Ecs.Systems;

using OpenTK.Mathematics;

using unnamed.Components.Map;
using unnamed.Components.Physics;
using unnamed.Components.Tags;
using unnamed.GameMap;
using unnamed.Prefabs;
using unnamed.Resources;

namespace unnamed.systems;

public sealed class MoveSystem : BaseSystem
{
    private static readonly Query Query = new QueryBuilder()
        .With<Transform>()
        .With<Velocity>()
        .Build();

    public override void Run(World world)
    {
        ref DeltaTime dt = ref world.GetResource<DeltaTime>();
        ref Map map = ref world.GetResource<Map>();

        foreach (Entity e in Query.AsEnumerator(world))
        {
            Update(world, ref dt, ref map, world.Handle(e));
        }
    }

    private static void Update(World world, ref DeltaTime dt, ref Map map, EntityHandle e)
    {
        ref Velocity velocity = ref e.Get<Velocity>();
        ref Transform transform = ref e.Get<Transform>();

        Vector2 halfWidth = new(transform.Size.X / 2, 0);
        Vector2 delta = velocity.Direction * velocity.Speed * dt;

        Vector2 position = transform.Position.Xy;
        Vector2 newPosition = position + delta;

        if (CanMoveTo(ref map, newPosition))
        {
            transform.Position.Xy = newPosition;
            return;
        }

        if (HandleWallCollision(e, new Vector3(newPosition.X, newPosition.Y, transform.Position.Z),
                halfWidth * velocity.Direction, world))
        {
            return;
        }

        Vector2 newPositionAlongX = position + new Vector2(delta.X, 0);
        if (CanMoveTo(ref map, newPositionAlongX))
        {
            transform.Position.Xy = newPositionAlongX;
            return;
        }

        Vector2 newPositionAlongY = position + new Vector2(0, delta.Y);
        if (CanMoveTo(ref map, newPositionAlongY))
        {
            transform.Position.Xy = newPositionAlongY;
        }

        return;

        bool CanMoveTo(ref Map map, Vector2 pos)
        {
            return !map.IsWallAt(world, pos + halfWidth) &&
                   !map.IsWallAt(world, pos - halfWidth);
        }
    }

    private static bool HandleWallCollision(EntityHandle handle, Vector3 position, Vector2 offset, World world)
    {
        if (!handle.Has<Projectile>())
        {
            return false;
        }

        position.Xy += offset;
        PrefabFactory.CreateExplosion(world, position, handle.Get<Projectile>().ExplosionAnimation);
        handle.Add(new MarkedToDestroy());
        return true;
    }
}