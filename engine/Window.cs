using OpenTK.Mathematics;

namespace Engine;

/// <summary>
///     The window as systems see it. Changes take effect at the end of the frame.
/// </summary>
public struct Window()
{
    /// Size in window coordinates, the same ones that the mouse position uses.
    public Vector2i Size { get; internal set; }

    /// A hidden cursor is also confined to the window.
    public bool IsCursorVisible = true;

    public bool IsClosing;
}