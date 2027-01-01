using Engine.Rendering;

using OpenTK.Mathematics;

namespace Unnamed.Prefabs;

public static class ParticleEffects
{
    public static readonly ParticleEffect SlimeSplash = new()
    {
        Colors = [new Color4(163, 206, 89, 255), new Color4(111, 168, 64, 255), new Color4(63, 125, 51, 255)],
        Offset = new Vector3(0f, 0f, 0.8f),
        OffsetRange = new Vector3(0.6f, 0.2f, 0.4f),
        Velocity = new Vector3(0f, 0f, 5f),
        VelocityRange = new Vector3(4f, 3f, 3f),
        Gravity = 20f,
        Lifetime = 1.2f,
        Size = 0.3f
    };

    public static readonly ParticleEffect SlimeTrail = new()
    {
        Colors = [new Color4(163, 206, 89, 120), new Color4(111, 168, 64, 120), new Color4(63, 125, 51, 120)],
        IsFlat = true,
        OffsetRange = new Vector3(0.7f, 0.35f, 0f),
        Lifetime = 6f,
        Size = 0.5f
    };

    public static readonly ParticleEffect Footprint = new()
    {
        Colors = [new Color4(0, 0, 0, 90)],
        IsFlat = true,
        Lifetime = 3f,
        Size = 0.4f
    };

    public static readonly ParticleEffect RuneGlow = new()
    {
        Colors = [new Color4(108, 207, 227, 255), new Color4(178, 236, 245, 255)],
        OffsetRange = new Vector3(0.5f, 0.3f, 0f),
        Velocity = new Vector3(0f, 0f, 2f),
        VelocityRange = new Vector3(0.2f, 0f, 0.8f),
        Lifetime = 1.2f,
        Size = 0.15f
    };
}