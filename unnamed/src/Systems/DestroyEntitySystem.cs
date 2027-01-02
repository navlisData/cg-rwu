using Engine;
using Engine.Ecs;
using Engine.Ecs.Querying;
using Engine.Ecs.Systems;

using Engine.Rendering;

using OpenTK.Mathematics;

using Unnamed.Components.Drops;
using Unnamed.Components.Map;
using Unnamed.Components.Tags;
using Unnamed.Enums;
using Unnamed.Prefabs;
using Unnamed.Resources;
using Unnamed.Utils.Loot;

namespace Unnamed.Systems;

public sealed partial class DestroyEntitySystem : BaseSystem
{
    private static readonly Query PlayerQuery = new QueryBuilder().With<Player>().Build();

    [ForEach]
    private static void Update(ref MarkedToDestroy mark, EntityHandle e, WorldView world, [Resource] in Time time)
    {
        mark.RemainingLifetime -= time.Delta;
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