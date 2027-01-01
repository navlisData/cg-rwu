using Engine.Ecs;
using Engine.Ecs.Querying;
using Engine.Ecs.Systems;

using engine.Rendering;

using OpenTK.Mathematics;

using unnamed.Components.Drops;
using unnamed.Components.Map;
using unnamed.Components.Tags;
using unnamed.Enums;
using unnamed.Prefabs;
using unnamed.Resources;
using unnamed.Utils.Loot;

namespace unnamed.systems;

public sealed partial class DestroyEntitySystem : BaseSystem
{
    private static readonly Query PlayerQuery = new QueryBuilder().With<Player>().Build();

    [ForEach]
    private static void Update(ref MarkedToDestroy mark, EntityHandle e, WorldView world, [Resource] in DeltaTime dt)
    {
        mark.RemainingLifetime -= dt;
        if (mark.RemainingLifetime > 0f)
        {
            return;
        }

        if (e.Has<LootTable>())
        {
            DropLoot(e, PlayerQuery.Single(world), world);
        }

        e.Commands.Destroy();
    }

    private static void DropLoot(EntityHandle handle, Entity player, WorldView world)
    {
        ref LootTable lootTable = ref handle.Get<LootTable>();
        Vector3 position = handle.Get<Transform>().Position;

        Span<DropType> drops = stackalloc DropType[lootTable.DropCount];
        int count = LootApi.Roll(lootTable, Random.Shared, drops);
        for (int i = 0; i < count; i++)
        {
#if DEBUG
            Console.WriteLine("Loot dropped: " + drops[i]);
#endif
            PrefabFactory.CreateDrop(world, drops[i], position, player);
        }

#if DEBUG
        if (count == 0)
        {
            Console.WriteLine("no drop this time :(");
        }
#endif
    }
}