using Engine.Ecs;
using Engine.Ecs.Systems;

using Engine.Rendering;

using OpenTK.Mathematics;

using Unnamed.Components.General;
using Unnamed.Components.Map;
using Unnamed.GameMap;
using Unnamed.Resources;

namespace Unnamed.Systems;

public sealed partial class SpawnerSystem : BaseSystem
{
    [ForEach]
    [WithAny<Transform, UiTransform>]
    private static void Update(ref Spawner spawner, EntityHandle e, WorldView world, [Resource] in DeltaTime dt,
        [Resource] in Map map)
    {
        spawner.SpawnTime += dt;
        if (spawner.SpawnTime < spawner.SpawnTimeMax)
        {
            return;
        }

        Random rng = Random.Shared;

        if (e.Has<Transform>())
        {
            Vector3 position = e.Get<Transform>().Position;

            if (spawner.SpawnEntity == null)
            {
                return;
            }

            for (int i = 0; i < spawner.SpawnAmount; i++)
            {
                if (rng.NextSingle() >= spawner.SpawnOdds)
                {
                    continue;
                }

                Vector2 variance = new((rng.NextSingle() * 2 * spawner.SpawnRadius) - spawner.SpawnRadius,
                    (rng.NextSingle() * 2 * spawner.SpawnRadius) - spawner.SpawnRadius);
                position.Xy += variance;

                if (spawner.AllowedSpawnLocations.HasValue)
                {
                    Tile? tile = map.GetTileAt(world, position.Xy);
                    if (!tile.HasValue || !((spawner.AllowedSpawnLocations & tile.Value.Flags) > 0))
                    {
                        continue;
                    }
                }

                spawner.SpawnEntity(world, position);
            }
        }
        else
        {
            Vector2 position = e.Get<UiTransform>().Offset;

            if (spawner.SpawnEntityA == null)
            {
                return;
            }

            for (int i = 0; i < spawner.SpawnAmount; i++)
            {
                if (rng.NextSingle() >= spawner.SpawnOdds)
                {
                    continue;
                }

                Vector2 variance = new((rng.NextSingle() * 2 * spawner.SpawnRadius) - spawner.SpawnRadius,
                    (rng.NextSingle() * 2 * spawner.SpawnRadius) - spawner.SpawnRadius);
                position += variance;
                spawner.SpawnEntityA(world, position);
            }
        }


        spawner.SpawnTime = 0f;
    }
}