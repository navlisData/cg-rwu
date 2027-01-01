using System.Diagnostics;
using System.Drawing;
using System.Runtime.CompilerServices;
using System.Runtime.InteropServices;

using engine.TextureProcessing;

using OpenTK.Graphics.OpenGL4;
using OpenTK.Mathematics;

namespace engine.Rendering;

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
    private readonly int uViewProjection;
    private readonly int vertexArray = GL.GenVertexArray();
    private readonly int vertexBuffer = GL.GenBuffer();
    private readonly Vertex[] vertices = new Vertex[MaxQuads * VerticesPerQuad];

    private Matrix2 clipLinear;
    private Vector2 clipTranslation;
    private int quadCount;
    private Texture2D? texture;

    public SpriteBatch()
    {
        this.uViewProjection = GL.GetUniformLocation(this.shader, "uViewProjection");

        GL.BindVertexArray(this.vertexArray);
        GL.BindBuffer(BufferTarget.ArrayBuffer, this.vertexBuffer);
        GL.BindBuffer(BufferTarget.ElementArrayBuffer, this.elementBuffer);

        EnableAttribute(0, 2, nameof(Vertex.Position));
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
    /// <param name="viewProjection">Combined view and projection matrix (must be orthographic).</param>
    public void Begin(Matrix4 viewProjection)
    {
        this.Flush();

        this.clipLinear = new Matrix2(viewProjection.Row0.Xy, viewProjection.Row1.Xy);
        this.clipTranslation = viewProjection.Row3.Xy;

        GL.UseProgram(this.shader);
        GL.UniformMatrix4(this.uViewProjection, false, ref viewProjection);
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

        Vector2 right = quad.Origin + quad.AxisX;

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
    ///     Returns whether the bounding box of the quad overlaps the view. <see cref="Draw" /> already checks this,
    ///     so it is only useful for skipping many quads at once.
    /// </summary>
    public bool IsVisible(in Quad quad)
    {
        // In clip space the view always spans [-1, 1].
        Quad clip = quad.Transform(this.clipLinear, this.clipTranslation);
        Vector2 center = clip.Origin + ((clip.AxisX + clip.AxisY) / 2f);
        float halfWidth = (MathF.Abs(clip.AxisX.X) + MathF.Abs(clip.AxisY.X)) / 2f;
        float halfHeight = (MathF.Abs(clip.AxisX.Y) + MathF.Abs(clip.AxisY.Y)) / 2f;

        return MathF.Abs(center.X) - halfWidth <= 1f && MathF.Abs(center.Y) - halfHeight <= 1f;
    }

    private static void EnableAttribute(int location, int componentCount, string field)
    {
        GL.EnableVertexAttribArray(location);
        GL.VertexAttribPointer(location, componentCount, VertexAttribPointerType.Float, false, VertexSize,
            Marshal.OffsetOf<Vertex>(field));
    }

    [StructLayout(LayoutKind.Sequential)]
    private struct Vertex(Vector2 position, Vector2 texCoord, Color4 overrideColor, float blendFactor)
    {
        public Vector2 Position = position;
        public Vector2 TexCoord = texCoord;
        public Color4 OverrideColor = overrideColor;
        public float BlendFactor = blendFactor;
    }
}