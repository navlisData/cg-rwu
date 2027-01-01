using Engine.Ecs;
using Engine.Ecs.Querying;
using Engine.Ecs.Systems;

using engine.Rendering;

using OpenTK.Mathematics;

using unnamed.Components.Physics;

namespace unnamed.Systems;

public sealed class FollowingSystem : BaseSystem
{
    private static readonly Query Query = new QueryBuilder()
        .With<Follows>()
        .With<Transform>()
        .Build();

    public override void Run(World world)
    {
        foreach (Entity e in Query.AsEnumerator(world))
        {
            EntityHandle handle = world.Handle(e);

            ref Follows follows = ref handle.Get<Follows>();
            Entity target = follows.Target;

            Vector3 targetPosition = world.Get<Transform>(target).Position;
            Vector2 positionDifference = (targetPosition - handle.Get<Transform>().Position).Xy;
            float distance = positionDifference.LengthFast;

            if (distance > follows.FollowRadius)
            {
                handle.Commands.Remove<Velocity>();
                continue;
            }

            handle.Commands.Add(new Velocity
            {
                Direction = Vector2.NormalizeFast(positionDifference), Speed = follows.Speed
            });
        }
    }
}