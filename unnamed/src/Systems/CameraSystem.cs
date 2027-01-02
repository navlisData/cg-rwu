using Engine;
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
    private static void Update(in Transform player, [Resource] ref Camera2D camera, [Resource] in Time time)
    {
        Vector2 onScreen = new(player.Position.X, player.Position.Y + player.Position.Z);
        camera.Position = Vector2.Lerp(camera.Position, onScreen, 5f * time.Delta);
    }
}