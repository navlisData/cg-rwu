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