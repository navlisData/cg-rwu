using Engine.Ecs;
using Engine.Ecs.Systems;

using unnamed.Enums;

namespace unnamed.Systems.SystemScheduler;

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

    /// <summary>
    /// Registers a system callback that runs only while the game is paused.
    /// </summary>
    /// <param name="scheduler">The scheduler to configure.</param>
    /// <param name="run">The system callback to execute.</param>
    /// <returns>The current scheduler instance.</returns>
    public static SystemScheduler<GameState> WhilePaused(
        this SystemScheduler<GameState> scheduler,
        Action<WorldView> run)
    {
        ArgumentNullException.ThrowIfNull(scheduler);
        ArgumentNullException.ThrowIfNull(run);

        return scheduler.Add(run, GameState.Paused);
    }

    /// <summary>
    /// Registers a system callback that runs only when the game is won.
    /// </summary>
    /// <param name="scheduler">The scheduler to configure.</param>
    /// <param name="run">The system callback to execute.</param>
    /// <returns>The current scheduler instance.</returns>
    public static SystemScheduler<GameState> WhenWon(
        this SystemScheduler<GameState> scheduler,
        Action<WorldView> run)
    {
        ArgumentNullException.ThrowIfNull(scheduler);
        ArgumentNullException.ThrowIfNull(run);

        return scheduler.Add(run, GameState.Won);
    }

    /// <summary>
    /// Registers a system callback that runs only when the game is lost.
    /// </summary>
    /// <param name="scheduler">The scheduler to configure.</param>
    /// <param name="run">The system callback to execute.</param>
    /// <returns>The current scheduler instance.</returns>
    public static SystemScheduler<GameState> WhenLost(
        this SystemScheduler<GameState> scheduler,
        Action<WorldView> run)
    {
        ArgumentNullException.ThrowIfNull(scheduler);
        ArgumentNullException.ThrowIfNull(run);

        return scheduler.Add(run, GameState.Lost);
    }
}