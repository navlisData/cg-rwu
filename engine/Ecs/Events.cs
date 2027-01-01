namespace Engine.Ecs;

/// <summary>
///     Everything of one kind that happened in the current frame, in order. Reading does not remove anything, so any
///     number of systems can react to the same event.
/// </summary>
/// <typeparam name="T">Event type.</typeparam>
public readonly struct Events<T>()
{
    private readonly List<T> events = [];

    public List<T>.Enumerator GetEnumerator()
    {
        return this.events.GetEnumerator();
    }

    public bool Contains(T value)
    {
        return this.events.Contains(value);
    }

    internal void Send(T value)
    {
        this.events.Add(value);
    }

    internal void Clear()
    {
        this.events.Clear();
    }
}
