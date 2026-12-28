using OpenTK.Mathematics;

namespace engine.Rendering;

/// <summary>
///     A parallelogram that a sprite is drawn onto.
/// </summary>
/// <param name="Origin">Where the top-left corner of the image ends up.</param>
/// <param name="AxisX">Vector from the top-left to the top-right corner of the image.</param>
/// <param name="AxisY">Vector from the top-left to the bottom-left corner of the image.</param>
public readonly record struct Quad(Vector2 Origin, Vector2 AxisX, Vector2 AxisY)
{
    /// <summary>
    ///     Creates an upright quad in a space where Y points up.
    /// </summary>
    /// <param name="position">Where the pivot is placed.</param>
    /// <param name="size">Width and height.</param>
    /// <param name="pivot">Normalized pivot, (0, 0) is the top-left of the image.</param>
    public static Quad YUp(Vector2 position, Vector2 size, Vector2 pivot)
    {
        return new Quad(
            position + new Vector2(-pivot.X * size.X, pivot.Y * size.Y),
            new Vector2(size.X, 0f),
            new Vector2(0f, -size.Y));
    }

    /// <summary>
    ///     Creates an upright quad in a space where Y points down, such as screen space.
    /// </summary>
    /// <inheritdoc cref="YUp" />
    public static Quad YDown(Vector2 position, Vector2 size, Vector2 pivot)
    {
        return new Quad(position - (size * pivot), new Vector2(size.X, 0f), new Vector2(0f, size.Y));
    }

    /// <summary>
    ///     Applies a linear transformation around the space's origin, followed by a translation.
    /// </summary>
    public Quad Transform(in Matrix2 linear, Vector2 translation)
    {
        return new Quad((this.Origin * linear) + translation, this.AxisX * linear, this.AxisY * linear);
    }
}