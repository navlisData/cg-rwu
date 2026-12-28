using Engine.Ecs;
using Engine.Ecs.Querying;
using Engine.Ecs.Systems;

using engine.Rendering;

using OpenTK.Mathematics;

using unnamed.Components.Tags;
using unnamed.Resources;

namespace unnamed.Systems;

public sealed class CameraSystem : BaseSystem
{
    private static readonly Query PlayerQuery = new QueryBuilder().With<Player>().Build();

    public override void Run(World world)
    {
        ref Camera2D camera = ref world.GetResource<Camera2D>();
        ref DeltaTime dt = ref world.GetResource<DeltaTime>();

        Entity player = PlayerQuery.Single(world);
        Vector2 playerPos = world.Get<Transform>(player).Position.Xy;

        camera.Position = Vector2.Lerp(camera.Position, playerPos, 5f * dt.Value);
    }
}
