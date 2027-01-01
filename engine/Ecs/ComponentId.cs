namespace Engine.Ecs;

/// <summary>
///     Numbers component types in the order they are first used, so that pools can be found by array index.
/// </summary>
internal readonly record struct ComponentId(int Value)
{
    private static int s_count;

    public static ComponentId Of<T>() where T : struct
    {
        return new ComponentId(Number<T>.Value);
    }

    private static class Number<T> where T : struct
    {
        public static readonly int Value = Interlocked.Increment(ref s_count) - 1;
    }
}