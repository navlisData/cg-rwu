using Engine.Ecs;

namespace Unnamed.Components.Tags;

/// <summary>
///     Ends the level once the player has stayed in range for long enough. Counts backwards while the player is away.
/// </summary>
public struct TriggerStageEnd
{
    public float Range;
    public float TimeRequired;
    public float TimeElapsed;

    /// Sprites with particle emitters that light up one after the other until the level ends.
    public Entity[] Lights;
}