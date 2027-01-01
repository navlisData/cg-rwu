using OpenTK.Mathematics;

namespace engine.Control;

/// <summary>
///     Input state of the current frame. Actions that were just triggered are in <see cref="Engine.Ecs.Events{T}" />.
/// </summary>
/// <typeparam name="TAction">Enum of everything the player can do.</typeparam>
public readonly struct Input<TAction>(HashSet<TAction> held, Vector2 mousePosition, float scroll)
    where TAction : struct, Enum
{
    /// <summary>
    ///     Mouse position in window coordinates, with the origin in the top left corner.
    /// </summary>
    public Vector2 MousePosition { get; } = mousePosition;

    /// <summary>
    ///     How far the mouse wheel moved since the last frame.
    /// </summary>
    public float Scroll { get; } = scroll;

    /// <summary>
    ///     Returns whether a key or button for the action is held down.
    /// </summary>
    public bool IsHeld(TAction action)
    {
        return held.Contains(action);
    }
}
