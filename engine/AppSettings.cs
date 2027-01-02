using OpenTK.Mathematics;
using OpenTK.Windowing.GraphicsLibraryFramework;

namespace Engine;

/// <typeparam name="TAction">Enum of everything the player can do.</typeparam>
public sealed class AppSettings<TAction>
    where TAction : struct, Enum
{
    public required string Title { get; init; }
    public required Vector2i WindowSize { get; init; }

    /// <inheritdoc cref="Rendering.RenderSettings.UiReferenceResolution" />
    public Vector2? UiReferenceResolution { get; init; }

    /// When there are more, the oldest ones disappear.
    public int MaxParticles { get; init; } = 4096;

    public Dictionary<Keys, TAction> Keys { get; init; } = [];
    public Dictionary<MouseButton, TAction> MouseButtons { get; init; } = [];
}