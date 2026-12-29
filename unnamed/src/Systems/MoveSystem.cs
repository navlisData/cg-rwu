using Engine.Ecs;
using Engine.Ecs.Systems;

using Engine.Rendering;

using OpenTK.Mathematics;

using Unnamed.Components.Map;
using Unnamed.Components.Physics;
using Unnamed.GameMap;
using Unnamed.Prefabs;
using Unnamed.Resources;

namespace Unnamed.Systems;

public sealed partial class MoveSystem : BaseSystem
{
    [ForEach]
    private static void Update(ref Transform transform, in Velocity velocity, EntityHandle e, WorldView world,
        [Resource] in DeltaTime dt, [Resource] in Map map)
    {
        Vector2 halfWidth = new(transform.Size.X / 2, 0);
        Vector2 delta = velocity.Direction * velocity.Speed * dt;

        Vector2 position = transform.Position.Xy;
        float height = transform.Position.Z;
        bool isProjectile = e.Has<Projectile>();
        Vector2 newPosition = position + delta;

        if (CanMoveTo(in map, newPosition))
        {
            transform.Position.Xy = newPosition;
            return;
        }

        if (HandleWallCollision(e, transform.Position, halfWidth * velocity.Direction, world))
        {
            return;
        }

        Vector2 newPositionAlongX = position + new Vector2(delta.X, 0);
        if (CanMoveTo(in map, newPositionAlongX))
        {
            transform.Position.Xy = newPositionAlongX;
            return;
        }

        Vector2 newPositionAlongY = position + new Vector2(0, delta.Y);
        if (CanMoveTo(in map, newPositionAlongY))
        {
            transform.Position.Xy = newPositionAlongY;
        }

        return;

        bool CanMoveTo(in Map map, Vector2 pos)
        {
            Vector3 left = new(pos - halfWidth) { Z = height };
            Vector3 right = new(pos + halfWidth) { Z = height };
            return isProjectile
                ? map.CanFlyThrough(world, left) && map.CanFlyThrough(world, right)
                : map.CanStandAt(world, left) && map.CanStandAt(world, right);
        }
    }

    private static bool HandleWallCollision(EntityHandle handle, Vector3 position, Vector2 offset, WorldView world)
    {
        if (!handle.Has<Projectile>())
        {
            return false;
        }

        position.Xy += offset;
        PrefabFactory.CreateExplosion(world, position, handle.Get<Projectile>().ExplosionAnimation);
        handle.Commands.Add(new MarkedToDestroy());
        return true;
    }
}