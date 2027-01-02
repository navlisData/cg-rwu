namespace Engine;

public struct Time()
{
    /// Seconds since the last frame, already scaled.
    public float Delta { get; internal set; }

    /// Speed of time from the next frame on. At 0, everything that depends on time stands still.
    public float Scale = 1f;
}