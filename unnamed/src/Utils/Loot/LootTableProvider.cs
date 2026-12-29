using Unnamed.Components.Drops;
using Unnamed.Enums;

namespace Unnamed.Utils.Loot;

public static class LootTableProvider
{
    public static readonly LootTable SlimeLootTable = new LootTableBuilder()
        .SetDropChance(0.5f)
        .SetDropCount(1)
        .AddLootOption(DropType.MaxHealthDrop, 50)
        .AddLootOption(DropType.UpdateHealthDrop, 50)
        .Build();
}