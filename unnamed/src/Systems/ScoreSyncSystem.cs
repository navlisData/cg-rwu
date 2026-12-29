using Engine.Ecs;
using Engine.Ecs.Systems;

using Engine.Rendering;

using Engine.TextureProcessing;

using Unnamed.Components.Rendering;
using Unnamed.Components.Tags;
using Unnamed.Components.UI;
using Unnamed.Texture.DigitTextures;

namespace Unnamed.Systems;

public sealed partial class ScoreSyncSystem : BaseSystem
{
    [ForEach]
    [With<Player>]
    [With<ScoreVisualDirty>]
    private static void Update(in ScoreDigits scoreDigits, Entity player, WorldView world,
        [Resource] in DigitTextureDatabase digitTextures)
    {
        foreach (Entity digitEntity in scoreDigits.digits)
        {
            if (!world.IsAlive(digitEntity))
            {
                continue;
            }

            EntityHandle digitHandle = world.Handle(digitEntity);

            ref ScoreDigit scoreDigit = ref digitHandle.Get<ScoreDigit>();
            DigitTexture digitTexture = digitTextures.GetDigitTexture(scoreDigit.Value);

            digitHandle.Get<StaticTextTexture>() = new StaticTextTexture(digitTexture.Texture, Pivot.TopRight);
        }

        world.Commands.On(player).Remove<ScoreVisualDirty>();
    }
}