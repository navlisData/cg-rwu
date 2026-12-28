using Engine.Ecs;

using unnamed.Components.Physics;

namespace unnamed.Utils;

public static class EntityOrder
{
    public static int ByPositionY(Entity a, Entity b, World world)
    {
        float aPos = world.Get<Transform>(a).Position.Y;
        float bPos = world.Get<Transform>(b).Position.Y;

        return bPos.CompareTo(aPos);
    }
}