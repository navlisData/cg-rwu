using engine.TextureProcessing;

namespace engine.Rendering;

/// <summary>
///     Many sprites that never move and are culled together, such as the tiles of a map chunk.
/// </summary>
public struct SpriteGroup
{
    /// Has to cover everything the sprites cover on screen.
    public Quad Bounds;

    public PlacedSprite[] Sprites;
}

public readonly record struct PlacedSprite(StaticSprite Sprite, Quad Quad);
