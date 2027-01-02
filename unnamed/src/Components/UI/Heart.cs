using Engine.Ecs;

namespace Unnamed.Components.UI;

/// <summary>
///     Shows a part of the owner's health.
/// </summary>
public struct Heart
{
    public Entity Owner;

    /// Position in the row, starting at 0.
    public int Index;
}