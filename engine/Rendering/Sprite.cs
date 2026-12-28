using engine.TextureProcessing;

using OpenTK.Mathematics;

namespace engine.Rendering;

public struct Sprite(StaticSprite frame, Color4? tint = null, bool isFlat = false)
{
    public StaticSprite Frame = frame;
    public Color4? Tint = tint;

    /// Whether the sprite lies on the ground instead of standing upright.
    public bool IsFlat = isFlat;
}
