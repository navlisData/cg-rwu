using Engine.Ecs;

using Engine.Ecs.State;

using Unnamed.Enums;
using Unnamed.Resources;

namespace Unnamed.Utils;

public static class PlayerScoreExtension
{
    public static void SetPlayerScore(this WorldView world, int scorePoints)
    {
        ref PlayerScore score = ref world.GetResource<PlayerScore>();
        score.Value = scorePoints;

        if (score.Value <= 0)
        {
            ref State<GameState> state = ref world.GetState<GameState>();
            state.QueueChange(GameState.Lost);
        }
    }

    public static void DecreasePlayerScore(this WorldView world, int score)
    {
        int newScore = Math.Max(0, world.GetResource<PlayerScore>().Value - score);
        SetPlayerScore(world, newScore);
    }

    public static void IncreasePlayerScore(this WorldView world, int score)
    {
        int newScore = world.GetResource<PlayerScore>().Value + score;
        SetPlayerScore(world, newScore);
    }
}