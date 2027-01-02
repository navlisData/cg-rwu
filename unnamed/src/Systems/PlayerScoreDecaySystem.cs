using Engine;
using Engine.Ecs;
using Engine.Ecs.Systems;

using Unnamed.Components.General;
using Unnamed.Components.Tags;
using Unnamed.Components.UI;
using Unnamed.Resources;
using Unnamed.Utils;

namespace Unnamed.Systems;

public sealed partial class PlayerScoreDecaySystem : BaseSystem
{
    private const float BaseDecayTickIntervalSeconds = 3f;
    private const float MinimumDecayTickIntervalSeconds = 1.2f;
    private const float DecayTickIntervalFactor = 0.80f;

    [ForEach]
    [With<Player>]
    [With<ScoreDigits>]
    private static void Update(Entity player, WorldView world, [Resource] in Level level, [Resource] in Time time,
        [Resource] ref PlayerScoreDecayTimer decayTimer)
    {
        float tickIntervalSeconds = CalculateDecayTickIntervalSeconds(level);

        decayTimer.ElapsedSeconds += time.Delta;

        if (decayTimer.ElapsedSeconds < tickIntervalSeconds)
        {
            return;
        }

        int elapsedTicks = (int)(decayTimer.ElapsedSeconds / tickIntervalSeconds);
        decayTimer.ElapsedSeconds -= elapsedTicks * tickIntervalSeconds;
        world.DecreasePlayerScore(player, elapsedTicks * PlayerScoreConstants.ScoreLossPerTick);
    }

    private static float CalculateDecayTickIntervalSeconds(int level)
    {
        int normalizedLevel = Math.Max(1, level);
        int levelSteps = normalizedLevel - 1;

        float scaledInterval = MinimumDecayTickIntervalSeconds
                               + ((BaseDecayTickIntervalSeconds - MinimumDecayTickIntervalSeconds)
                                  * MathF.Pow(DecayTickIntervalFactor, levelSteps));

        return MathF.Max(MinimumDecayTickIntervalSeconds, scaledInterval);
    }
}