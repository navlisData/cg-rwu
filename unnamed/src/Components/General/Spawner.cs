using Engine.Ecs;

using OpenTK.Mathematics;

using unnamed.Components.UI;
using unnamed.Enums;

namespace unnamed.Components.General;

public struct Spawner(
    float spawnTimeMax,
    int spawnOdds,
    int spawnAmount,
    float spawnRadius,
    Func<World, Vector3, Entity>? spawnEntity,
    Func<World, AbsolutePosition, Entity>? spawnEntityA,
    TileFlags? allowedSpawnLocations)
{
    public readonly Func<World, Vector3, Entity>? SpawnEntity = spawnEntity;
    public readonly Func<World, AbsolutePosition, Entity>? SpawnEntityA = spawnEntityA;
    public readonly float SpawnTimeMax = spawnTimeMax;
    public readonly int SpawnOdds = spawnOdds;
    public readonly int SpawnAmount = spawnAmount;
    public readonly float SpawnRadius = spawnRadius;
    public readonly TileFlags? AllowedSpawnLocations = allowedSpawnLocations;

    public float SpawnTime = 0;
}