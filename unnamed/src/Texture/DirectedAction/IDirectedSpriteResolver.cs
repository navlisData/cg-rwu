using Engine.TextureProcessing;

using Unnamed.Enums;

namespace Unnamed.Texture.DirectedAction;

public interface IDirectedSpriteResolver
{
    VisualType Get(byte actionIndex, CharacterDirection dir);
}