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
        foreach (PlacedSprite sprite in sprites)
        {
            min = Vector3.ComponentMin(min, sprite.Quad.Bounds.Min);
            max = Vector3.ComponentMax(max, sprite.Quad.Bounds.Max);
        }

        this.Bounds = new Box3(min, max);
    }
}

/// <param name="IsObstacle">Whether it can hide things that <see cref="SeeThrough" /> should reveal.</param>
public readonly record struct PlacedSprite(StaticSprite Sprite, Quad Quad, bool IsObstacle = false);
