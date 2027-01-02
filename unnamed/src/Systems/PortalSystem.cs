using Engine;
using Engine.Ecs;
using Engine.Ecs.Querying;
using Engine.Ecs.State;
using Engine.Ecs.Systems;
using Engine.Rendering;

using OpenTK.Mathematics;

using Unnamed.Components.Map;
using Unnamed.Components.Tags;
using Unnamed.Enums;
using Unnamed.GameMap;
using Unnamed.Resources;

namespace Unnamed.Systems;

public sealed partial class PortalSystem : BaseSystem
{
    private const float ParticlesPerLight = 12f;

    private static readonly Query PlayerQuery = new QueryBuilder().With<Player>().With<Transform>().Build();

    [ForEach]
    private static void Update(ref TriggerStageEnd stageEnd, in Transform transform, WorldView world,
        [Resource] in Time time, [Resource] ref State<GameState> gameState)
    {
        if (!PlayerQuery.TrySingle(world, out Entity player))
        {
            return;
        }

        Vector3 distance = world.Get<Transform>(player).Position - transform.Position;
        bool isPlayerInRange = distance.Xy.Length <= stageEnd.Range && Map.FloorAt(distance.Z) == 0;
        stageEnd.TimeElapsed = Math.Clamp(stageEnd.TimeElapsed + (isPlayerInRange ? time.Delta : -time.Delta), 0f,
            stageEnd.TimeRequired);

        float litCount = stageEnd.TimeElapsed / stageEnd.TimeRequired * stageEnd.Lights.Length;
        for (int i = 0; i < stageEnd.Lights.Length; i += 1)
        {
            float brightness = Math.Clamp(litCount - i, 0f, 1f);
            ref Sprite light = ref world.Get<Sprite>(stageEnd.Lights[i]);
            light.Tint = (light.Tint ?? Color4.White) with { A = brightness };
            world.Get<ParticleEmitter>(stageEnd.Lights[i]).ParticlesPerSecond = brightness * ParticlesPerLight;
        }

        if (stageEnd.TimeElapsed >= stageEnd.TimeRequired)
        {
            world.Commands.On(player).Add<Hidden>();
            gameState.QueueChange(GameState.Won);
        }
    }
}