using OpenTK.Mathematics;

namespace Engine.Rendering;

/// <summary>
///     Looks at the ground from an angle, so that height moves things up on the screen.
/// </summary>
public struct Camera2D
{
    /// Everything closer to or further from the camera is cut off.
    private const float DepthRange = 1000f;

    /// Maps Y (away from the viewer) and Z (up) to the vertical screen axis and to depth.
    private static readonly Matrix4 Oblique = new(
        1f, 0f, 0f, 0f,
        0f, 1f, -1f, 0f,
        0f, 1f, 1f, 0f,
        0f, 0f, 0f, 1f);

    /// Point on the ground in the center of the screen.
    public Vector2 Position;

    public float Rotation;
    public float Zoom;
    public float OrthographicSize;
    public Vector2i Viewport;

    public readonly Matrix4 ViewProjection
    {
        get
        {
            float halfHeight = this.OrthographicSize * 0.5f / this.Zoom;
            float halfWidth = halfHeight * this.Viewport.X / this.Viewport.Y;

            return Oblique *
                   Matrix4.CreateTranslation(-this.Position.X, -this.Position.Y, this.Position.Y) *
                   Matrix4.CreateRotationZ(-this.Rotation) *
                   Matrix4.CreateOrthographicOffCenter(-halfWidth, halfWidth, -halfHeight, halfHeight,
                       -DepthRange, DepthRange);
        }
    }

    /// Smallest box around the part of the ground that is on screen.
    public readonly Box2 VisibleGround
    {
        get
        {
            Vector2 a = this.ScreenToGround(Vector2.Zero);
            Vector2 b = this.ScreenToGround(new Vector2(this.Viewport.X, 0f));
            Vector2 c = this.ScreenToGround(new Vector2(0f, this.Viewport.Y));
            Vector2 d = this.ScreenToGround(this.Viewport);

            return new Box2(
                Vector2.ComponentMin(Vector2.ComponentMin(a, b), Vector2.ComponentMin(c, d)),
                Vector2.ComponentMax(Vector2.ComponentMax(a, b), Vector2.ComponentMax(c, d)));
        }
    }

    /// <summary>
    ///     Returns the point on the ground that is visible at a screen position in pixels.
    /// </summary>
    /// <param name="screen">Position on screen.</param>
    /// <param name="height">Height of the ground.</param>
    public readonly Vector2 ScreenToGround(Vector2 screen, float height = 0f)
    {
        float x = (2f * screen.X / this.Viewport.X) - 1f;
        float y = 1f - (2f * screen.Y / this.Viewport.Y);
        Vector4 world = new Vector4(x, y, 0f, 1f) * Matrix4.Invert(this.ViewProjection);

        // All points with the same Y + Z share a screen position.
        return new Vector2(world.X, world.Y + world.Z - height);
    }
}