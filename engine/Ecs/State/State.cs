namespace engine.Ecs.State;

/// <summary>
///     The current state of the game and the one requested for the next frame.
/// </summary>
/// <param name="initial">Starting state</param>
/// <typeparam name="TEnum">Underlying enum</typeparam>
public struct State<TEnum>(TEnum initial) where TEnum : Enum
{
    private TEnum next = initial;
    private TEnum current = initial;

    /// <summary>
    ///     Requests a state change. The scheduler makes it after all systems have run. If there are several requests,
    ///     the last one counts.
    /// </summary>
    public void QueueChange(TEnum nextState)
    {
        this.next = nextState;
    }

    public readonly TEnum Current()
    {
        return this.current;
    }

    /// <summary>
    ///     Makes the requested change. Returns <c>false</c> if there is none.
    /// </summary>
    internal bool TryChange(out TEnum previous)
    {
        previous = this.current;
        this.current = this.next;
        return !EqualityComparer<TEnum>.Default.Equals(previous, this.current);
    }
}
