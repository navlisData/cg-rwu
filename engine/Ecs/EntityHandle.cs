using System.Runtime.CompilerServices;

namespace Engine.Ecs;

/// <summary>
///     Lightweight convenience wrapper combining a world context with an entity identity.
/// </summary>
/// <remarks>
///     This type is intended to be short-lived: components store only <see cref="Entity"/> (Id + Version).
///     It can only add or remove components through <see cref="Commands" />.
/// </remarks>
public readonly struct EntityHandle
{
    private readonly World world;
    private readonly Entity entity;

    /// <summary>
    ///     Creates a new handle bound to a specific world and entity identity.
    /// </summary>
    /// <param name="world">Owning world.</param>
    /// <param name="entity">Entity identity (Id + Version).</param>
    internal EntityHandle(World world, in Entity entity)
    {
        this.world = world ?? throw new ArgumentNullException(nameof(world));
        this.entity = entity;
    }

    /// <summary>
    ///     Queues changes to this entity instead of applying them immediately.
    /// </summary>
    public EntityCommands Commands => this.world.Commands.On(this.entity);

    /// <summary>
    ///     Extracts the underlying entity identity (Id + Version).
    /// </summary>
    /// <returns>The entity identity.</returns>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public Entity ToEntity()
    {
        return this.entity;
    }

    /// <summary>
    ///     Returns whether this handle currently points to a live entity.
    /// </summary>
    /// <returns><c>true</c> if the entity is alive; otherwise <c>false</c>.</returns>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public bool IsAlive()
    {
        return this.world.IsAlive(this.entity);
    }

    /// <summary>
    ///     Gets a by-ref reference to component <typeparamref name="T" /> for this entity.
    /// </summary>
    /// <typeparam name="T">Component type.</typeparam>
    /// <returns>By-ref component reference.</returns>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public ref T Get<T>() where T : struct
    {
        return ref this.world.Get<T>(this.entity);
    }

    /// <summary>
    ///     Returns whether this entity currently has component <typeparamref name="T" />.
    ///     Validates the identity (Id + Version) before access.
    /// </summary>
    /// <typeparam name="T">Component type.</typeparam>
    /// <returns><c>true</c> if the component is present; otherwise <c>false</c>.</returns>
    /// <exception cref="InvalidOperationException">Thrown if the identity is invalid.</exception>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public bool Has<T>() where T : struct
    {
        return this.world.Has<T>(this.entity);
    }
}