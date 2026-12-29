using Engine.Ecs;
using Engine.Ecs.Systems;

using Unnamed.Enums;

namespace Unnamed.Systems.SystemScheduler;

public static class GameSchedulerExtensions
{
    /// <summary>
    /// Registers a system callback that runs in every game state.
    /// </summary>
    /// <param name="scheduler">The scheduler to configure.</param>
    /// <param name="run">The system callback to execute.</param>
    /// <returns>The current scheduler instance.</returns>
    public static SystemScheduler<GameState> Always(
        this SystemScheduler<GameState> scheduler,
        Action<WorldView> run)
    {
        ArgumentNullException.ThrowIfNull(scheduler);
        ArgumentNullException.ThrowIfNull(run);

        return scheduler.Add(run);
    }

    /// <summary>
    /// Registers a system callback that runs only while gameplay is active.
    /// </summary>
    /// <param name="scheduler">The scheduler to configure.</param>
    /// <param name="run">The system callback to execute.</param>
    /// <returns>The current scheduler instance.</returns>
    public static SystemScheduler<GameState> DuringGameplay(
        this SystemScheduler<GameState> scheduler,
        Action<WorldView> run)
    {
        ArgumentNullException.ThrowIfNull(scheduler);
        ArgumentNullException.ThrowIfNull(run);

        return scheduler.Add(run, GameState.InGame);
    }
}