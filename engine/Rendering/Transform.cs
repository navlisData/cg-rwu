using OpenTK.Mathematics;

namespace engine.Rendering;

public struct Transform
{
    /// X and Y on the ground, Z is the height above it.
    public Vector3 Position;

    public Vector2 Size;
    public float Scale;
    public float Rotation;

    /// <summary>
    ///     Places a sprite at the position, rotated and scaled around its pivot.
    /// </summary>
    /// <param name="pivot">Normalized pivot, (0, 0) is the top-left of the image.</param>
    /// <param name="isFlat">Whether the sprite lies on the ground instead of standing upright.</param>
    public readonly Quad ToQuad(Vector2 pivot, bool isFlat)
    {
        Matrix2 linear = Matrix2.CreateRotation(this.Rotation) * Matrix2.CreateScale(this.Scale);
        Vector2 origin = new Vector2(-pivot.X * this.Size.X, pivot.Y * this.Size.Y) * linear;
        Vector2 axisX = new Vector2(this.Size.X, 0f) * linear;
        Vector2 axisY = new Vector2(0f, -this.Size.Y) * linear;

        return new Quad(this.Position + ToWorld(origin), ToWorld(axisX), ToWorld(axisY));

        Vector3 ToWorld(Vector2 v)
        {
            return isFlat ? new Vector3(v.X, v.Y, 0f) : new Vector3(v.X, 0f, v.Y);
        }
    }
}
