namespace Unnamed.Components.Drops;

/// <summary>
///     Changes the maximum health of the player who picks it up.
/// </summary>
/// <param name="deltaUnits">The health delta in units.</param>
public readonly struct MaxHealthDrop(int deltaUnits)
{
    public int MaxHealthDeltaUnits { get; } = deltaUnits;

    /// <summary>
    ///     Default delta used when an explicit value is not provided.
    /// </summary>
    public static MaxHealthDrop Default => new(deltaUnits: 2);
}