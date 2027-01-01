using Engine.Ecs;
using Engine.Ecs.Querying;
using Engine.Ecs.Systems;

using Engine.Rendering;

using OpenTK.Mathematics;

using Unnamed.Components.Physics;
using Unnamed.Components.Tags;

namespace Unnamed.Systems;

public sealed partial class FollowingSystem : BaseSystem
{
    /// <summary>
    ///     Enemies push each other away below this share of the distance at which their sprites touch.
    /// </summary>
    private const float Spacing = 2f / 3f;

    /// <summary>
    ///     Above 1, pushing apart wins against walking to the same point.
    /// </summary>
    private const float PushStrength = 3f;

    private static readonly Query EnemyQuery = new QueryBuilder()
        .With<Enemy>().With<Transform>().Build();

    [ForEach]
    private static void Update(in Follows follows, in Transform transform, EntityHandle e, WorldView world)
    {
        ref PathsToHere paths = ref world.Get<PathsToHere>(follows.Target);
        Vector3 position = transform.Position;

        // The straight distance is cheaper and never longer than the way.
        if (paths.StraightDistanceFrom(position) > follows.FollowRadius ||
            paths.DistanceFrom(position) > follows.FollowRadius)
        {
            e.Commands.Remove<Velocity>();
            return;
        }

        Vector2 direction = (paths.NextPoint(position, transform.Size.X / 2) - position).Xy;
        if (direction != Vector2.Zero)
        {
            direction.Normalize();
        }

        if (e.Has<Enemy>())
        {
            direction += PushFromOthers(e.ToEntity(), transform, world);
        }

        if (direction.LengthSquared > 1f)
        {
            direction.Normalize();
        }

        e.Commands.Add(new Velocity { Direction = direction, Speed = follows.Speed });
    }

    // shortcut: compares every following enemy with all others.
    //           For many hundred followers this needs something like a grid.
    private static Vector2 PushFromOthers(Entity self, in Transform transform, WorldView world)
    {
        Vector2 push = Vector2.Zero;
        foreach (Entity other in EnemyQuery.AsEnumerator(world))
        {
            ref Transform otherTransform = ref world.Get<Transform>(other);
            Vector3 away = transform.Position - otherTransform.Position;
            float spacing = Spacing * (VisibleRadius(transform) + VisibleRadius(otherTransform));
            float distanceSquared = away.LengthSquared;
            if (other == self || distanceSquared == 0f || distanceSquared >= spacing * spacing)
            {
                continue;
            }

            float distance = MathF.Sqrt(distanceSquared);
            push += away.Xy / distance * (1f - (distance / spacing));
        }

        return push * PushStrength;
    }

    private static float VisibleRadius(in Transform transform)
    {
        return transform.Size.X * transform.Scale / 2f;
    }
}