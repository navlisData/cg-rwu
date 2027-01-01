using OpenTK.Graphics.OpenGL4;
using OpenTK.Mathematics;

namespace engine.Rendering;

/// <summary>
///     Shadow mapping: stores the highest surface along every ray of light, everything below it is in shadow.
///     A pixel of the map corresponds to the point where its ray reaches height 0.
/// </summary>
public sealed class ShadowMap : IDisposable
{
    private const int Size = 2048;
    private const float DepthRange = 1000f;

    private readonly int framebuffer = GL.GenFramebuffer();

    public ShadowMap()
    {
        GL.BindTexture(TextureTarget.Texture2D, this.Texture);
        GL.TexImage2D(TextureTarget.Texture2D, 0, PixelInternalFormat.DepthComponent24, Size, Size, 0,
            PixelFormat.DepthComponent, PixelType.Float, IntPtr.Zero);
        GL.TexParameter(TextureTarget.Texture2D, TextureParameterName.TextureMinFilter, (int)TextureMinFilter.Nearest);
        GL.TexParameter(TextureTarget.Texture2D, TextureParameterName.TextureMagFilter, (int)TextureMagFilter.Nearest);
        GL.TexParameter(TextureTarget.Texture2D, TextureParameterName.TextureWrapS, (int)TextureWrapMode.ClampToEdge);
        GL.TexParameter(TextureTarget.Texture2D, TextureParameterName.TextureWrapT, (int)TextureWrapMode.ClampToEdge);

        GL.BindFramebuffer(FramebufferTarget.Framebuffer, this.framebuffer);
        GL.FramebufferTexture2D(FramebufferTarget.Framebuffer, FramebufferAttachment.DepthAttachment,
            TextureTarget.Texture2D, this.Texture, 0);
        GL.DrawBuffer(DrawBufferMode.None);
        GL.ReadBuffer(ReadBufferMode.None);
        GL.BindFramebuffer(FramebufferTarget.Framebuffer, 0);
    }

    public int Texture { get; } = GL.GenTexture();

    /// Projection for drawing into the map.
    public Matrix4 ViewProjection { get; private set; }

    /// Maps the world to texture coordinates and depth.
    public Matrix4 WorldToTexture { get; private set; }

    /// Depth difference that surfaces need to shade each other, so that they don't shade themselves.
    public float Bias { get; private set; }

    public float Strength { get; private set; }

    public void Dispose()
    {
        GL.DeleteFramebuffer(this.framebuffer);
        GL.DeleteTexture(this.Texture);
    }

    /// <summary>
    ///     Clears the map and makes it the render target.
    /// </summary>
    /// <param name="sun">Light that casts the shadows.</param>
    /// <param name="camera">Shadows are only available for what this camera sees.</param>
    /// <param name="highest">Height of the highest point that the camera sees.</param>
    public void Begin(in Sun sun, in Camera2D camera, float highest)
    {
        Box2 ground = camera.VisibleGround;

        // Raised points are seen in front of the ground behind them, and their light ray ends further along.
        Vector2 offset = (sun.ShadowDirection - Vector2.UnitY) * highest;
        Vector2 min = ground.Min + Vector2.ComponentMin(Vector2.Zero, offset);
        Vector2 max = ground.Max + Vector2.ComponentMax(Vector2.Zero, offset);

        float pixelsPerUnit = sun.PixelsPerUnit;
        while (MathF.Max(max.X - min.X, max.Y - min.Y) * pixelsPerUnit > Size - 2)
        {
            pixelsPerUnit /= 2f;
        }

        // Pixels have to stay at the same place in the world, otherwise shadows flicker when the camera moves.
        Vector2i first = new((int)MathF.Floor(min.X * pixelsPerUnit), (int)MathF.Floor(min.Y * pixelsPerUnit));
        Vector2i last = new((int)MathF.Ceiling(max.X * pixelsPerUnit), (int)MathF.Ceiling(max.Y * pixelsPerUnit));
        Vector2i size = last - first;
        min = first.ToVector2() / pixelsPerUnit;
        max = last.ToVector2() / pixelsPerUnit;

        Matrix4 alongLight = Matrix4.Identity;
        alongLight.Row2.Xy = sun.ShadowDirection;
        this.ViewProjection = alongLight *
                              Matrix4.CreateOrthographicOffCenter(min.X, max.X, min.Y, max.Y, -DepthRange, DepthRange);

        Vector3 half = new(size.X / (2f * Size), size.Y / (2f * Size), 0.5f);
        this.WorldToTexture = this.ViewProjection * Matrix4.CreateScale(half) * Matrix4.CreateTranslation(half);

        // A slope changes its height by about a pixel within a pixel of the map.
        this.Bias = 2f / pixelsPerUnit / (2f * DepthRange);
        this.Strength = sun.Strength;

        GL.BindFramebuffer(FramebufferTarget.Framebuffer, this.framebuffer);
        GL.Viewport(0, 0, size.X, size.Y);
        GL.Clear(ClearBufferMask.DepthBufferBit);
    }

    /// <summary>
    ///     Makes the window the render target again.
    /// </summary>
    public static void End(in Camera2D camera)
    {
        GL.BindFramebuffer(FramebufferTarget.Framebuffer, 0);
        GL.Viewport(0, 0, camera.Viewport.X, camera.Viewport.Y);
    }
}
