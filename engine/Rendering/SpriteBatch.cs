using System.Diagnostics;
using System.Drawing;
using System.Runtime.CompilerServices;
using System.Runtime.InteropServices;

using Engine.TextureProcessing;

using OpenTK.Graphics.OpenGL4;
using OpenTK.Mathematics;

namespace Engine.Rendering;

/// <summary>
///     Draws textured quads in submission order. Consecutive quads that share a texture are sent to the GPU
///     in a single draw call, and quads outside the view are skipped.
/// </summary>
public sealed class SpriteBatch : IDisposable
{
    private const int MaxQuads = 2048;
    private const int VerticesPerQuad = 4;
    private const int IndicesPerQuad = 6;

    private static readonly int VertexSize = Unsafe.SizeOf<Vertex>();

    private readonly int elementBuffer = GL.GenBuffer();
    private readonly int shader = Shader.Setup("sprite.vert", "sprite.frag");
    private readonly int uAlphaCutoff;
    private readonly int uCutoutCenter;
    private readonly int uCutoutPixelsPerUnit;
    private readonly int uCutoutPosition;
    private readonly int uCutoutRadius;
    private readonly int uShadowBias;
    private readonly int uShadowStrength;
    private readonly int uViewProjection;
    private readonly int uWorldToShadowMap;
    private readonly int vertexArray = GL.GenVertexArray();
    private readonly int vertexBuffer = GL.GenBuffer();
    private readonly Vertex[] vertices = new Vertex[MaxQuads * VerticesPerQuad];

    private int quadCount;
    private Texture2D? texture;
    private Matrix4 viewProjection;

    public SpriteBatch()
    {
        this.uAlphaCutoff = GL.GetUniformLocation(this.shader, "uAlphaCutoff");
        this.uCutoutCenter = GL.GetUniformLocation(this.shader, "uCutoutCenter");
        this.uCutoutPixelsPerUnit = GL.GetUniformLocation(this.shader, "uCutoutPixelsPerUnit");
        this.uCutoutPosition = GL.GetUniformLocation(this.shader, "uCutoutPosition");
        this.uCutoutRadius = GL.GetUniformLocation(this.shader, "uCutoutRadius");
        this.uShadowBias = GL.GetUniformLocation(this.shader, "uShadowBias");
        this.uShadowStrength = GL.GetUniformLocation(this.shader, "uShadowStrength");
        this.uViewProjection = GL.GetUniformLocation(this.shader, "uViewProjection");
        this.uWorldToShadowMap = GL.GetUniformLocation(this.shader, "uWorldToShadowMap");

        GL.UseProgram(this.shader);
        GL.Uniform1(GL.GetUniformLocation(this.shader, "uShadowMap"), 1);

        GL.BindVertexArray(this.vertexArray);
        GL.BindBuffer(BufferTarget.ArrayBuffer, this.vertexBuffer);
        GL.BindBuffer(BufferTarget.ElementArrayBuffer, this.elementBuffer);

        EnableAttribute(0, 3, nameof(Vertex.Position));
        EnableAttribute(1, 2, nameof(Vertex.TexCoord));
        EnableAttribute(2, 4, nameof(Vertex.OverrideColor));
        EnableAttribute(3, 1, nameof(Vertex.BlendFactor));

        ushort[] indices = new ushort[MaxQuads * IndicesPerQuad];
        for (int quad = 0; quad < MaxQuads; quad++)
        {
            int index = quad * IndicesPerQuad;
            int vertex = quad * VerticesPerQuad;
            indices[index] = (ushort)vertex;
            indices[index + 1] = (ushort)(vertex + 1);
            indices[index + 2] = (ushort)(vertex + 2);
            indices[index + 3] = (ushort)(vertex + 2);
            indices[index + 4] = (ushort)(vertex + 1);
            indices[index + 5] = (ushort)(vertex + 3);
        }

        GL.BufferData(BufferTarget.ElementArrayBuffer, indices.Length * sizeof(ushort), indices,
            BufferUsageHint.StaticDraw);
    }

    public void Dispose()
    {
        GL.DeleteVertexArray(this.vertexArray);
        GL.DeleteBuffer(this.vertexBuffer);
        GL.DeleteBuffer(this.elementBuffer);
        GL.DeleteProgram(this.shader);
    }

    /// <summary>
    ///     Sets the projection for all following quads. Quads that are still pending are drawn with the previous one.
    /// </summary>
    /// <param name="newViewProjection">Combined view and projection matrix (must be orthographic).</param>
    /// <param name="alphaCutoff">Pixels of the texture with this alpha or less are skipped.</param>
    /// <param name="shadows">Shadows that fall onto the quads.</param>
    /// <param name="cutout">Hole in the quads.</param>
    public void Begin(in Matrix4 newViewProjection, float alphaCutoff = 0f, ShadowMap? shadows = null,
        Cutout? cutout = null)
    {
        this.Flush();
        this.viewProjection = newViewProjection;

        GL.UseProgram(this.shader);
        GL.UniformMatrix4(this.uViewProjection, false, ref this.viewProjection);
        GL.Uniform1(this.uAlphaCutoff, alphaCutoff);

        // The map must not be bound while it is drawn to.
        GL.ActiveTexture(TextureUnit.Texture1);
        GL.BindTexture(TextureTarget.Texture2D, shadows?.Texture ?? 0);
        GL.Uniform1(this.uShadowStrength, shadows?.Strength ?? 0f);
        if (shadows is not null)
        {
            Matrix4 worldToShadowMap = shadows.WorldToTexture;
            GL.UniformMatrix4(this.uWorldToShadowMap, false, ref worldToShadowMap);
            GL.Uniform1(this.uShadowBias, shadows.Bias);
        }

        GL.Uniform1(this.uCutoutRadius, cutout?.Radius ?? 0f);
        if (cutout is { } hole)
        {
            GL.Uniform2(this.uCutoutCenter, hole.Center);
            GL.Uniform1(this.uCutoutPixelsPerUnit, hole.PixelsPerUnit);
            GL.Uniform3(this.uCutoutPosition, hole.Position);
        }
    }

    /// <summary>
    ///     Queues a part of a texture to be drawn onto a quad.
    /// </summary>
    /// <param name="newTexture">Texture to sample.</param>
    /// <param name="source">Region of the texture in pixels.</param>
    /// <param name="quad">Target quad in the space of the current projection.</param>
    /// <param name="overrideColor">RGB is mixed into the texture color, alpha is multiplied with the texture alpha.</param>
    /// <param name="blendFactor">0 keeps the RGB of the texture, 1 replaces it with <paramref name="overrideColor" />.</param>
    public void Draw(Texture2D newTexture, RectangleF source, in Quad quad, Color4 overrideColor, float blendFactor)
    {
        Debug.Assert(blendFactor is >= 0f and <= 1f);

        if (!this.IsVisible(quad))
        {
            return;
        }

        if (newTexture != this.texture || this.quadCount == MaxQuads)
        {
            this.Flush();
            this.texture = newTexture;
        }

        // Images are flipped on load, so V runs from bottom to top.
        float u0 = source.Left / newTexture.Width;
        float u1 = source.Right / newTexture.Width;
        float v0 = 1f - (source.Top / newTexture.Height);
        float v1 = 1f - (source.Bottom / newTexture.Height);

        Vector3 right = quad.Origin + quad.AxisX;

        Span<Vertex> target = this.vertices.AsSpan(this.quadCount * VerticesPerQuad, VerticesPerQuad);
        target[0] = new Vertex(quad.Origin, new Vector2(u0, v0), overrideColor, blendFactor);
        target[1] = new Vertex(right, new Vector2(u1, v0), overrideColor, blendFactor);
        target[2] = new Vertex(quad.Origin + quad.AxisY, new Vector2(u0, v1), overrideColor, blendFactor);
        target[3] = new Vertex(right + quad.AxisY, new Vector2(u1, v1), overrideColor, blendFactor);
        this.quadCount++;
    }

    /// <summary>
    ///     Draws all pending quads. Has to be called at the end of a frame.
    /// </summary>
    public void Flush()
    {
        if (this.quadCount == 0)
        {
            return;
        }

        GL.UseProgram(this.shader);
        GL.BindVertexArray(this.vertexArray);
        GL.ActiveTexture(TextureUnit.Texture0);
        GL.BindTexture(TextureTarget.Texture2D, this.texture!.Handle);

        // Respecifying the whole buffer lets the driver hand out fresh memory instead of waiting for earlier draws.
        GL.BindBuffer(BufferTarget.ArrayBuffer, this.vertexBuffer);
        GL.BufferData(BufferTarget.ArrayBuffer, this.quadCount * VerticesPerQuad * VertexSize, this.vertices,
            BufferUsageHint.StreamDraw);
        GL.DrawElements(PrimitiveType.Triangles, this.quadCount * IndicesPerQuad, DrawElementsType.UnsignedShort, 0);

        this.quadCount = 0;
    }

    /// <summary>
    ///     Drops all pending quads without drawing them.
    /// </summary>
    public void Discard()
    {
        this.quadCount = 0;
    }

    /// <summary>
    ///     Returns whether the bounding box of the quad overlaps the view. <see cref="Draw" /> already checks this.
    /// </summary>
    public bool IsVisible(in Quad quad)
    {
        // In clip space the view always spans [-1, 1].
        Vector2 axisX = this.ToClip(quad.AxisX);
        Vector2 axisY = this.ToClip(quad.AxisY);
        Vector2 center = this.ToClip(quad.Origin) + this.viewProjection.Row3.Xy + ((axisX + axisY) / 2f);
        float halfWidth = (MathF.Abs(axisX.X) + MathF.Abs(axisY.X)) / 2f;
        float halfHeight = (MathF.Abs(axisX.Y) + MathF.Abs(axisY.Y)) / 2f;

        return MathF.Abs(center.X) - halfWidth <= 1f && MathF.Abs(center.Y) - halfHeight <= 1f;
    }

    /// <summary>
    ///     Returns whether the screen area covered by the box overlaps the view.
    /// </summary>
    public bool IsVisible(in Box3 box)
    {
        Vector2 center = this.ToClip(box.Center) + this.viewProjection.Row3.Xy;
        Vector2 x = this.ToClip(new Vector3(box.HalfSize.X, 0f, 0f));
        Vector2 y = this.ToClip(new Vector3(0f, box.HalfSize.Y, 0f));
        Vector2 z = this.ToClip(new Vector3(0f, 0f, box.HalfSize.Z));

        return MathF.Abs(center.X) - MathF.Abs(x.X) - MathF.Abs(y.X) - MathF.Abs(z.X) <= 1f &&
               MathF.Abs(center.Y) - MathF.Abs(x.Y) - MathF.Abs(y.Y) - MathF.Abs(z.Y) <= 1f;
    }

    private Vector2 ToClip(Vector3 direction)
    {
        return (direction.X * this.viewProjection.Row0.Xy) +
               (direction.Y * this.viewProjection.Row1.Xy) +
               (direction.Z * this.viewProjection.Row2.Xy);
    }

    private static void EnableAttribute(int location, int componentCount, string field)
    {
        GL.EnableVertexAttribArray(location);
        GL.VertexAttribPointer(location, componentCount, VertexAttribPointerType.Float, false, VertexSize,
            Marshal.OffsetOf<Vertex>(field));
    }

    /// <summary>
    ///     A circular hole in everything between a position and the viewer.
    /// </summary>
    /// <param name="Position">Point in the world. Things behind or below it are kept.</param>
    /// <param name="Center">Center of the circle, given by the ground that is visible there.</param>
    /// <param name="Radius">Radius of the circle.</param>
    /// <param name="PixelsPerUnit">Size of the dither pattern.</param>
    public readonly record struct Cutout(Vector3 Position, Vector2 Center, float Radius, float PixelsPerUnit);

    [StructLayout(LayoutKind.Sequential)]
    private struct Vertex(Vector3 position, Vector2 texCoord, Color4 overrideColor, float blendFactor)
    {
        public Vector3 Position = position;
        public Vector2 TexCoord = texCoord;
        public Color4 OverrideColor = overrideColor;
        public float BlendFactor = blendFactor;
    }
}