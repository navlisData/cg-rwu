using System.Runtime.CompilerServices;
using System.Runtime.InteropServices;

using OpenTK.Graphics.OpenGL4;
using OpenTK.Mathematics;

namespace Engine.Rendering;

/// <summary>
///     Draws all particles with one instanced draw call. Each particle is sent to the GPU only once.
/// </summary>
internal sealed class ParticleRenderer : IDisposable
{
    private static readonly int ParticleSize = Unsafe.SizeOf<ParticleBuffer.Particle>();

    private readonly int buffer = GL.GenBuffer();
    private readonly int shader = Shader.Setup("particle.vert", "particle.frag");
    private readonly int uTime;
    private readonly int uViewProjection;
    private readonly int vertexArray = GL.GenVertexArray();

    private ParticleBuffer.Particle[]? ring;
    private long uploaded;

    public ParticleRenderer()
    {
        this.uTime = GL.GetUniformLocation(this.shader, "uTime");
        this.uViewProjection = GL.GetUniformLocation(this.shader, "uViewProjection");

        GL.BindVertexArray(this.vertexArray);
        GL.BindBuffer(BufferTarget.ArrayBuffer, this.buffer);
        EnableAttribute(0, 3, nameof(ParticleBuffer.Particle.Start));
        EnableAttribute(1, 1, nameof(ParticleBuffer.Particle.StartTime));
        EnableAttribute(2, 3, nameof(ParticleBuffer.Particle.Velocity));
        EnableAttribute(3, 1, nameof(ParticleBuffer.Particle.Lifetime));
        EnableAttribute(4, 3, nameof(ParticleBuffer.Particle.Color));
        EnableAttribute(5, 1, nameof(ParticleBuffer.Particle.Size));
        EnableAttribute(6, 1, nameof(ParticleBuffer.Particle.Gravity));
        EnableAttribute(7, 1, nameof(ParticleBuffer.Particle.GroundHeight));
    }

    public void Dispose()
    {
        GL.DeleteVertexArray(this.vertexArray);
        GL.DeleteBuffer(this.buffer);
        GL.DeleteProgram(this.shader);
    }

    /// <summary>
    ///     Draws the particles as solid squares, so they need the depth buffer but no sorting.
    /// </summary>
    public void Draw(ParticleBuffer particles, Matrix4 viewProjection)
    {
        if (particles.Time >= particles.End)
        {
            return;
        }

        this.Upload(particles);

        GL.UseProgram(this.shader);
        GL.UniformMatrix4(this.uViewProjection, false, ref viewProjection);
        GL.Uniform1(this.uTime, particles.Time);
        GL.BindVertexArray(this.vertexArray);
        GL.DrawArraysInstanced(PrimitiveType.TriangleStrip, 0, 4,
            (int)Math.Min(particles.Total, particles.Ring.Length));
    }

    private void Upload(ParticleBuffer particles)
    {
        int capacity = particles.Ring.Length;
        GL.BindBuffer(BufferTarget.ArrayBuffer, this.buffer);

        // Every world has its own particles.
        if (this.ring != particles.Ring)
        {
            this.ring = particles.Ring;
            this.uploaded = 0;
            GL.BufferData(BufferTarget.ArrayBuffer, capacity * ParticleSize, IntPtr.Zero, BufferUsageHint.DynamicDraw);
        }

        this.uploaded = Math.Max(this.uploaded, particles.Total - capacity);
        while (this.uploaded < particles.Total)
        {
            // New particles may continue at the start of the ring.
            int first = (int)(this.uploaded % capacity);
            int count = (int)Math.Min(particles.Total - this.uploaded, capacity - first);
            GL.BufferSubData(BufferTarget.ArrayBuffer, first * ParticleSize, count * ParticleSize,
                ref particles.Ring[first]);
            this.uploaded += count;
        }
    }

    private static void EnableAttribute(int location, int componentCount, string field)
    {
        GL.EnableVertexAttribArray(location);
        GL.VertexAttribPointer(location, componentCount, VertexAttribPointerType.Float, false, ParticleSize,
            Marshal.OffsetOf<ParticleBuffer.Particle>(field));
        GL.VertexAttribDivisor(location, 1);
    }
}