using Engine.Ecs;
using Engine.Ecs.Systems;

using Engine.Rendering;

using Unnamed.Components.UI;
using Unnamed.Resources;

namespace Unnamed.Systems;

public sealed partial class ScoreSystem : BaseSystem
{
    [ForEach]
    [With<ScoreDisplay>]
    private static void Update(ref Text text, [Resource] in PlayerScore score)
    {
        text.Value = score.Value.ToString();
    }
}