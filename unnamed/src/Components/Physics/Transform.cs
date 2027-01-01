using engine.Rendering;

using OpenTK.Mathematics;

namespace unnamed.Components.Physics;

public struct Transform
{
    public Vector2 Size;
    public float Scale;
    public float Rotation;
    public float Height;

    /// <summary>
    ///     Returns the world quad of a sprite that is rotated and scaled around its pivot and lifted by the height.
    /// </summary>
    /// <param name="position">World position of the pivot.</param>
    /// <param name="pivot">Normalized pivot of the sprite.</param>
    public readonly Quad ToQuad(Vector2 position, Vector2 pivot)
    {
        Matrix2 linear = Matrix2.CreateRotation(this.Rotation) * Matrix2.CreateScale(this.Scale);
        return Quad.YUp(Vector2.Zero, this.Size, pivot).Transform(linear, position + new Vector2(0f, this.Height));
    }
}