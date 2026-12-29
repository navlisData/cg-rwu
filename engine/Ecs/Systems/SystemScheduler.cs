using engine.Ecs.State;

namespace Engine.Ecs.Systems;

/// <summary>
/// Executes registered system callbacks in order and only when their state condition matches, then changes the state
/// if a system asked for it.
/// </summary>
/// <typeparam name="TState">The enum type representing the current execution state.</typeparam>
public sealed class SystemScheduler<TState>
    where TState : struct, Enum
{
    private static readonly Func<TState, bool> Always = static _ => true;
    private readonly List<Entry> entries = new();
    private readonly List<Hook> enterHooks = [];
    private readonly List<Hook> exitHooks = [];

    /// <summary>
    /// Registers a system callback that always runs, regardless of the current state.
    /// </summary>
    /// <param name="run">The system callback to execute.</param>
    /// <returns>The current scheduler instance.</returns>
    public SystemScheduler<TState> Add(Action<WorldView> run)
    {
        ArgumentNullException.ThrowIfNull(run);

        this.entries.Add(new Entry(run, Always));
        return this;
    }

    /// <summary>
    /// Registers a system callback with a state condition.
    /// </summary>
    /// <param name="run">The system callback to execute.</param>
    /// <param name="canRun">The state predicate that decides whether the callback should run.</param>
    /// <returns>The current scheduler instance.</returns>
    public SystemScheduler<TState> Add(Action<WorldView> run, Func<TState, bool> canRun)
    {
        ArgumentNullException.ThrowIfNull(run);
        ArgumentNullException.ThrowIfNull(canRun);

        this.entries.Add(new Entry(run, canRun));
        return this;
    }

    /// <summary>
    /// Registers a system callback that runs only for a single state value.
    /// </summary>
    /// <param name="run">The system callback to execute.</param>
    /// <param name="requiredState">The state in which the callback is allowed to run.</param>
    /// <returns>The current scheduler instance.</returns>
    public SystemScheduler<TState> Add(Action<WorldView> run, TState requiredState)
    {
        ArgumentNullException.ThrowIfNull(run);

        this.entries.Add(new Entry(
            run,
            state => EqualityComparer<TState>.Default.Equals(state, requiredState)));

        return this;
    }

    /// <summary>
    /// Registers a callback that runs once whenever the state changes to the given one.
    /// </summary>
    public SystemScheduler<TState> OnEnter(TState state, Action<World> run)
    {
        this.enterHooks.Add(new Hook(state, run));
        return this;
    }

    /// <summary>
    /// Registers a callback that runs once whenever the state changes from the given one to another, before the
    /// callbacks for the new state.
    /// </summary>
    public SystemScheduler<TState> OnExit(TState state, Action<World> run)
    {
        this.exitHooks.Add(new Hook(state, run));
        return this;
    }

    /// <summary>
    /// Executes all registered systems whose condition matches the current state, and applies queued changes after each.
    /// The state stays the same for all of them. A change they ask for happens at the end.
    /// </summary>
    /// <param name="world">The world passed to each system. It needs a state of type <typeparamref name="TState" />.</param>
    public void Run(World world)
    {
        ref State<TState> state = ref world.GetState<TState>();
        TState current = state.Current();

        foreach (Entry entry in this.entries)
        {
            if (entry.CanRun(current))
            {
                entry.Run(world);
                world.Commands.Apply();
            }
        }

        if (state.TryChange(out TState previous))
        {
            RunHooks(this.exitHooks, previous, world);
            RunHooks(this.enterHooks, state.Current(), world);
        }
    }

    private static void RunHooks(List<Hook> hooks, TState state, World world)
    {
        foreach (Hook hook in hooks)
        {
            if (EqualityComparer<TState>.Default.Equals(hook.State, state))
            {
                hook.Run(world);
                world.Commands.Apply();
            }
        }
    }

    private sealed record Entry(Action<WorldView> Run, Func<TState, bool> CanRun);

    private sealed record Hook(TState State, Action<World> Run);
}