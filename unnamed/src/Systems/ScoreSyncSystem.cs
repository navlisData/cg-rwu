using Engine.Ecs;
using Engine.Ecs.Systems;

using engine.Rendering;

using engine.TextureProcessing;

using unnamed.Components.Rendering;
using unnamed.Components.Tags;
using unnamed.Components.UI;
using unnamed.Texture.DigitTextures;

namespace unnamed.systems;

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