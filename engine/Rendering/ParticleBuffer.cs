using System.Runtime.InteropServices;

using OpenTK.Mathematics;

namespace Engine.Rendering;

/// <summary>
///     Stores initial particle state. All changes are computed on the GPU.
/// </summary>
internal sealed class ParticleBuffer
{
    public ParticleBuffer(int capacity)
    {
        ArgumentOutOfRangeException.ThrowIfNegativeOrZero(capacity);
        this.Ring = new Particle[capacity];
    }

    public Particle[] Ring { get; }

    /// Number of particles that were ever created.
    public long Total { get; private set; }

    public float Time { get; private set; }

    /// No particle exists after this time.
    public float End { get; private set; }

    public void Burst(ParticleEffect effect, Vector3 position, int count)
    {
        Random rng = Random.Shared;
        for (int i = 0; i < count; i += 1)
        {
            Color4 color = effect.Colors[rng.Next(effect.Colors.Length)];
            float lifetime = effect.Lifetime * (1f - (0.5f * rng.NextSingle()));
            this.Ring[this.Total % this.Ring.Length] = new Particle
            {
                Start = position + effect.Offset + (effect.OffsetRange * RandomDirection()),
                StartTime = this.Time,
                Velocity = effect.Velocity + (effect.VelocityRange * RandomDirection()),
                Lifetime = lifetime,
                Color = new Vector4(color.R, color.G, color.B, color.A),
                Size = effect.Size,
                Gravity = effect.Gravity,
                GroundHeight = position.Z,
                IsFlat = effect.IsFlat ? 1f : 0f
            };
            this.Total += 1;
            this.End = MathF.Max(this.End, this.Time + lifetime);
        }

        return;

        Vector3 RandomDirection()
        {
            return (new Vector3(rng.NextSingle(), rng.NextSingle(), rng.NextSingle()) * 2f) - Vector3.One;
        }
    }

    public void Advance(float deltaTime)
    {
        this.Time += deltaTime;
    }

    [StructLayout(LayoutKind.Sequential)]
    public struct Particle
    {
        public Vector3 Start;
        public float StartTime;
        public Vector3 Velocity;
        public float Lifetime;
        public Vector4 Color;
        public float Size;
        public float Gravity;
        public float GroundHeight;
        public float IsFlat;
    }
}