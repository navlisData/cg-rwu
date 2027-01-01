using Engine.Ecs;
using Engine.Ecs.Systems;

using Engine.Rendering;

using OpenTK.Mathematics;

using Unnamed.Components.Tags;
using Unnamed.Resources;

namespace Unnamed.Systems;

public sealed partial class CameraSystem : BaseSystem
{
    [ForEach]
    [With<Player>]
    private static void Update(in Transform player, [Resource] ref Camera2D camera, [Resource] in DeltaTime dt)
    {
        camera.Position = Vector2.Lerp(camera.Position, player.Position.Xy, 5f * dt.Value);
    }
}