using OpenTK.Mathematics;

namespace engine.Rendering;

/// <summary>
///     A parallelogram that a sprite is drawn onto.
///     In the world, X points right, Y away from the viewer and Z up. On screen, Y points down and Z is unused.
/// </summary>
/// <param name="Origin">Where the top-left corner of the image ends up.</param>
/// <param name="AxisX">Vector from the top-left to the top-right corner of the image.</param>
/// <param name="AxisY">Vector from the top-left to the bottom-left corner of the image.</param>
public readonly record struct Quad(Vector3 Origin, Vector3 AxisX, Vector3 AxisY)
{
    /// <summary>
    ///     Creates a quad that lies on the ground.
    /// </summary>
    /// <param name="corner">Left corner that is closest to the viewer.</param>
    /// <param name="size">Width and depth.</param>
    public static Quad Flat(Vector3 corner, Vector2 size)
    {
        return new Quad(corner + new Vector3(0f, size.Y, 0f), new Vector3(size.X, 0f, 0f), new Vector3(0f, -size.Y, 0f));
    }

    /// <summary>
    ///     Creates an upright quad that faces the viewer.
    /// </summary>
    /// <param name="corner">Bottom left corner.</param>
    /// <param name="size">Width and height.</param>
    public static Quad Standing(Vector3 corner, Vector2 size)
    {
        return new Quad(corner + new Vector3(0f, 0f, size.Y), new Vector3(size.X, 0f, 0f), new Vector3(0f, 0f, -size.Y));
    }

    /// <summary>
    ///     Creates a quad on the screen.
    /// </summary>
    /// <param name="position">Where the pivot is placed.</param>
    /// <param name="size">Width and height.</param>
    /// <param name="pivot">Normalized pivot, (0, 0) is the top-left of the image.</param>
    public static Quad OnScreen(Vector2 position, Vector2 size, Vector2 pivot)
    {
        return new Quad(new Vector3(position - (size * pivot)), new Vector3(size.X, 0f, 0f), new Vector3(0f, size.Y, 0f));
    }

    /// <summary>
    ///     Moves the quad in front of others without changing where it appears on screen.
    /// </summary>
    public Quad TowardsViewer(float distance)
    {
        return this with { Origin = this.Origin + new Vector3(0f, -distance, distance) };
    }
}
