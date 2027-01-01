using Engine.TextureProcessing;

using Unnamed.Enums;

namespace Unnamed.Texture.DirectedAction;

public sealed class DirectedActionDirectedSpriteResolver<TAction> : IDirectedSpriteResolver
    where TAction : struct, Enum
{
    public DirectedActionMapper<TAction> SpriteByDirectedAction { get; } = new();

    private VisualType Get(TAction action, CharacterDirection dir)
    {
        return this.SpriteByDirectedAction[action, dir];
    }

    private static TAction FromIndex(byte index)
    {
        if (!Enum.IsDefined(typeof(TAction), index))
        {
            throw new ArgumentOutOfRangeException(nameof(index));
        }

        return (TAction)Enum.ToObject(typeof(TAction), index);
    }

    public VisualType Get(byte actionIndex, CharacterDirection dir)
    {
        return this.Get(FromIndex(actionIndex), dir);
    }
}