using Engine.Ecs;
using Engine.Ecs.Systems;

using Engine.Rendering;

using Engine.TextureProcessing;

using Unnamed.Components.Rendering;
using Unnamed.Components.Tags;
using Unnamed.Texture.DirectedAction;
using Unnamed.Texture.NonDirectionalAction;

namespace Unnamed.Systems;

public sealed partial class CharacterVisualSystem : BaseSystem
{
    [ForEach]
    [With<Character>]
    [WithAny<AlignedCharacter, NonDirectionalCharacter>]
    [Without<Hidden>]
    private static void Update(EntityHandle e, [Resource] in AssetStore assetStore,
        [Resource] in DirectedActionDatabase directedActionDatabase,
        [Resource] in NonDirectionalActionDatabase nonDirectionalActionDatabase)
    {
        VisualType resolvedType;
        if (e.Has<AlignedCharacter>())
        {
            ref AlignedCharacter alignedCharacter = ref e.Get<AlignedCharacter>();
            IDirectedSpriteResolver directedActionByChar =
                directedActionDatabase.GetByCharacterType(alignedCharacter.CharacterType);
            resolvedType = directedActionByChar.Get(alignedCharacter.ActionIndex, alignedCharacter.CharacterDirection);
        }
        else
        {
            ref NonDirectionalCharacter nonDirectionalCharacter = ref e.Get<NonDirectionalCharacter>();
            INonDirectionalSpriteResolver nonDirectionalResolver =
                nonDirectionalActionDatabase.GetByCharacterType(nonDirectionalCharacter.CharacterType);
            resolvedType = nonDirectionalResolver.Get(nonDirectionalCharacter.ActionIndex);
        }

        switch (resolvedType)
        {
            case VisualType.StaticSpriteKey staticSprite:
                StaticSprite spriteById = assetStore.Get(staticSprite.Key);
                if (e.Has<Sprite>())
                {
                    e.Get<Sprite>().Frame = spriteById;
                }
                else
                {
                    e.Commands.Add(new Sprite(spriteById));
                }

                break;
            case VisualType.AnimationSpriteKey animationSprite:
                AnimationClip clipById = assetStore.Get(animationSprite.Key);
                if (e.Has<AnimatedSprite>())
                {
                    e.Get<AnimatedSprite>().RequestedAnimation = clipById;
                }
                else
                {
                    e.Commands.Add(new AnimatedSprite { RequestedAnimation = clipById });
                }

                break;
        }
    }
}