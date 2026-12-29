using System.Runtime.CompilerServices;

using engine.Ecs.State;

namespace Engine.Ecs;

/// <summary>
///     What systems can do with a <see cref="World" />: read and change components, but not add or remove them or
///     entities, because that could break references and running queries. Use <see cref="Commands" /> for that.
/// </summary>
public readonly struct WorldView
{
    internal WorldView(World world)
    {
        this.World = world;
    }

    public static implicit operator WorldView(World world)
    {
        return new WorldView(world);
    }

    internal World World { get; }

    /// <inheritdoc cref="Engine.Ecs.World.Commands" />
    public Commands Commands => this.World.Commands;

    /// <inheritdoc cref="Engine.Ecs.World.Handle" />
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public EntityHandle Handle(in Entity e)
    {
        return this.World.Handle(e);
    }

    /// <inheritdoc cref="Engine.Ecs.World.IsAlive(in Entity)" />
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public bool IsAlive(in Entity e)
    {
        return this.World.IsAlive(e);
    }

    /// <inheritdoc cref="Engine.Ecs.World.Get{T}" />
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public ref T Get<T>(Entity e) where T : struct
    {
        return ref this.World.Get<T>(e);
    }

    /// <inheritdoc cref="Engine.Ecs.World.Has{T}" />
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public bool Has<T>(in Entity e) where T : struct
    {
        return this.World.Has<T>(e);
    }

    /// <inheritdoc cref="Engine.Ecs.World.GetResource{T}" />
    public ref T GetResource<T>() where T : struct
    {
        return ref this.World.GetResource<T>();
    }

    /// <inheritdoc cref="Engine.Ecs.World.TryGetResource{T}" />
    public bool TryGetResource<T>(out T value) where T : struct
    {
        return this.World.TryGetResource(out value);
    }

    /// <inheritdoc cref="Engine.Ecs.World.GetState{T}" />
    public ref State<T> GetState<T>() where T : Enum
    {
        return ref this.World.GetState<T>();
    }
}
