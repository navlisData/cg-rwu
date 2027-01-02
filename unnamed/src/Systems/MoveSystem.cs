using Engine;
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
        [Resource] in Time time, [Resource] in Map map)
    {
        Vector2 halfWidth = new(transform.Size.X / 2, 0);
        Vector2 delta = velocity.Direction * velocity.Speed * time.Delta;

        Vector2 position = transform.Position.Xy;
        bool isProjectile = e.Has<Projectile>();
        if (!isProjectile && map.IsStairsAt(world, position))
        {
            // Stairs look three times as long as they are deep.
            delta.Y /= 3f;
        }

        float height = transform.Position.Z;
        Vector2 newPosition = position + delta;

        if (CanMoveTo(in map, newPosition))
        {
            transform.Position = new Vector3(newPosition) { Z = height };
            return;
        }

        if (HandleWallCollision(e, transform.Position, halfWidth * velocity.Direction, world))
        {
            return;
        }

        Vector2 newPositionAlongX = position + new Vector2(delta.X, 0);
        if (CanMoveTo(in map, newPositionAlongX))
        {
            transform.Position = new Vector3(newPositionAlongX) { Z = height };
            return;
        }

        Vector2 newPositionAlongY = position + new Vector2(0, delta.Y);
        if (CanMoveTo(in map, newPositionAlongY))
        {
            transform.Position = new Vector3(newPositionAlongY) { Z = height };
        }

        return;

        bool CanMoveTo(in Map map, Vector2 pos)
        {
            Vector3 middle = new(pos) { Z = height };
            Vector3 side = new(halfWidth);
            if (isProjectile)
            {
                return map.CanFlyThrough(world, middle - side) && map.CanFlyThrough(world, middle + side);
            }

            // Both sides have to fit the new height, or there might be no way back.
            if (!map.TryStepTo(world, middle, out middle.Z) ||
                !map.TryStepTo(world, middle - side, out _) || !map.TryStepTo(world, middle + side, out _))
            {
                return false;
            }

            height = middle.Z;
            return true;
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