using engine.Rendering;

using OpenTK.Mathematics;

namespace unnamed.Components.Physics;

public struct Transform
{
    /// X and Y on the ground, Z is the height above it.
    public Vector3 Position;

    public Vector2 Size;
    public float Scale;
    public float Rotation;

    /// <summary>
    ///     Returns the world quad of a sprite that is rotated and scaled around its pivot. Height moves it up.
    /// </summary>
    /// <param name="pivot">Normalized pivot of the sprite.</param>
    public readonly Quad ToQuad(Vector2 pivot)
    {
        Matrix2 linear = Matrix2.CreateRotation(this.Rotation) * Matrix2.CreateScale(this.Scale);
        return Quad.YUp(Vector2.Zero, this.Size, pivot).Transform(linear, this.Position.Xy + new Vector2(0f, this.Position.Z));
    }
}