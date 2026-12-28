using engine.TextureProcessing;

using OpenTK.Mathematics;

namespace engine.Rendering;

/// <summary>
///     Many solid sprites that never move and are culled together, such as the tiles of a map chunk.
/// </summary>
public readonly struct SpriteGroup
{
    public readonly Box3 Bounds;
    public readonly PlacedSprite[] Sprites;

    public SpriteGroup(PlacedSprite[] sprites)
    {
        this.Sprites = sprites;

        Vector3 min = new(float.PositiveInfinity);
        Vector3 max = new(float.NegativeInfinity);
        foreach ((_, Quad quad) in sprites)
        {
            min = Vector3.ComponentMin(min, quad.Bounds.Min);
            max = Vector3.ComponentMax(max, quad.Bounds.Max);
        }

        this.Bounds = new Box3(min, max);
    }
}

public readonly record struct PlacedSprite(StaticSprite Sprite, Quad Quad);
