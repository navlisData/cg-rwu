namespace Unnamed.Components.Drops;

/// <summary>
///     Changes the health of the player who picks it up.
/// </summary>
/// <param name="deltaUnits">The health delta in units.</param>
public readonly struct UpdateHealthDrop(int deltaUnits)
{
    public int HealthDeltaUnits { get; } = deltaUnits;

    /// <summary>
    ///     Default delta used when an explicit value is not provided.
    /// </summary>
    public static UpdateHealthDrop Default => new(deltaUnits: 2);
}