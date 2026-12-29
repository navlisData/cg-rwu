using Unnamed.Enums;

namespace Unnamed.Components.Drops;

/// <summary>
///     One possible drop in a <see cref="LootTable" />.
/// </summary>
/// <param name="type">The drop type.</param>
/// <param name="weight">The selection weight (must be &gt; 0).</param>
public readonly struct LootEntry(DropType type, ushort weight)
{
    public DropType Type { get; } = type;
    public ushort Weight { get; } = weight;
}