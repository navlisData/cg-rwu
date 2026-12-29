using Engine.Ecs;
using Engine.Ecs.Systems;

using Engine.Rendering;

using OpenTK.Mathematics;

using Unnamed.Components.Physics;

namespace Unnamed.Systems;

public sealed partial class FollowingSystem : BaseSystem
{
    [ForEach]
    private static void Update(in Follows follows, in Transform transform, EntityHandle e, WorldView world)
    {
        Vector3 targetPosition = world.Get<Transform>(follows.Target).Position;
        Vector2 positionDifference = (targetPosition - transform.Position).Xy;
        float distance = positionDifference.LengthFast;

        if (distance > follows.FollowRadius)
        {
            e.Commands.Remove<Velocity>();
            return;
        }

        e.Commands.Add(new Velocity
        {
            Direction = Vector2.NormalizeFast(positionDifference),
            Speed = follows.Speed
        });
    }
}