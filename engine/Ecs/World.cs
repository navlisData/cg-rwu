using System.Runtime.CompilerServices;

using Engine.Ecs.Pools;

using engine.Ecs.State;

namespace Engine.Ecs;

/// <summary>
///     ECS world: owns entity lifecycle and component pools, and provides query building.
/// </summary>
/// <remarks>
///     - Not thread-safe.
///     - Entities are identified by integer IDs; a per-ID version counter prevents stale handles.
///     - Component pools use sparse-set storage and are instantiated lazily per component type.
/// </remarks>
public sealed class World
{
    private readonly List<int> freeIds = new();
    private readonly Dictionary<Type, object> resources = new();
    private int nextId;

    /// Indexed by <see cref="ComponentId" />, <c>null</c> for components that this world has not used yet.
    private IComponentPool?[] pools = new IComponentPool?[64];

    private EntityState[] states = new EntityState[256];
    private int[] versions = new int[256];

    public World()
    {
        this.Commands = new Commands(this);
    }

    /// <summary>
    ///     Queued changes. Systems should use them instead of changing entities directly.
    /// </summary>
    public Commands Commands { get; }

    private enum EntityState : byte
    {
        Free,
        Reserved,
        Alive
    }

    /// <summary>
    ///     Creates a new entity and returns its identity.
    /// </summary>
    public Entity CreateEntity()
    {
        Entity e = this.ReserveEntity();
        this.Activate(e);
        return e;
    }

    /// <summary>
    ///     Returns an identity that no other entity gets, but that is not alive until <see cref="Activate" />.
    /// </summary>
    internal Entity ReserveEntity()
    {
        int id = this.freeIds.Count > 0 ? this.PopFreeId() : this.nextId++;
        this.EnsureCapacityForId(id);
        this.states[id] = EntityState.Reserved;

        // Raising it here instead of on destruction makes 1 the first version, so default(Entity) is never alive.
        int version = ++this.versions[id];
        return new Entity(id, version);
    }

    internal void Activate(in Entity e)
    {
        this.states[e.Id] = EntityState.Alive;
    }

    /// <summary>
    ///     Returns whether the entity is alive or will be.
    /// </summary>
    internal bool IsAliveOrReserved(in Entity e)
    {
        return e.Id < this.states.Length && this.states[e.Id] != EntityState.Free && this.versions[e.Id] == e.Version;
    }

    /// <summary>
    ///     Creates a new entity and returns a convenience handle bound to this world.
    /// </summary>
    /// <returns>A handle that can be used to add/remove/get components fluently.</returns>
    public EntityHandle Create()
    {
        Entity entity = this.CreateEntity();
        return new EntityHandle(this, entity);
    }

    /// <summary>
    ///     Creates a stack-only handle for ergonomic entity operations in this world.
    /// </summary>
    /// <param name="e">Entity identity.</param>
    /// <returns>A stack-only handle bound to this world.</returns>
    public EntityHandle Handle(in Entity e)
    {
        return new EntityHandle(this, in e);
    }

    /// <summary>
    ///     Returns whether the given entity identity refers to a currently live entity in this world.
    /// </summary>
    /// <param name="e">Entity identity.</param>
    /// <returns><c>true</c> if alive and version matches; otherwise <c>false</c>.</returns>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public bool IsAlive(in Entity e)
    {
        return this.IsAlive(e.Id, e.Version);
    }

    /// <summary>
    ///     Throws if the entity identity is not valid in this world at this time.
    /// </summary>
    /// <param name="e">Entity identity to validate.</param>
    /// <exception cref="InvalidOperationException">Thrown if the identity is invalid.</exception>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public void Validate(in Entity e)
    {
        if (!this.IsAlive(e.Id, e.Version))
        {
            throw new InvalidOperationException($"Invalid entity handle (Id={e.Id}, Version={e.Version}).");
        }
    }

    /// <summary>
    ///     Gets a by-ref reference to component <typeparamref name="T" /> for the given entity.
    /// </summary>
    /// <typeparam name="T">Component type.</typeparam>
    /// <param name="e">Entity identity (Id + Version).</param>
    /// <returns>By-ref reference to the component in pool storage.</returns>
    public ref T Get<T>(Entity e) where T : struct
    {
        this.Validate(e);
        return ref this.GetPool<T>().GetRef(e.Id);
    }

    /// <summary>
    ///     Returns <c>true</c> if the given entity currently has component <typeparamref name="T" />.
    /// </summary>
    /// <typeparam name="T">Component type.</typeparam>
    /// <param name="e">Entity identity.</param>
    /// <returns><c>true</c> if present; otherwise <c>false</c>.</returns>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public bool Has<T>(in Entity e) where T : struct
    {
        this.Validate(e);
        return this.GetPool<T>().Has(e.Id);
    }

    /// <summary>
    ///     Adds (or overwrites) component <typeparamref name="T" /> for the given entity.
    /// </summary>
    /// <typeparam name="T">Component type.</typeparam>
    /// <param name="e">Entity identity.</param>
    /// <param name="value">Component value.</param>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public void Add<T>(in Entity e, in T value = default) where T : struct
    {
        this.Validate(e);
        this.GetPool<T>().Add(e.Id, value);
    }

    /// <summary>
    ///     Removes component <typeparamref name="T" /> from the given entity if present.
    /// </summary>
    /// <typeparam name="T">Component type.</typeparam>
    /// <param name="e">Entity identity.</param>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public void Remove<T>(in Entity e) where T : struct
    {
        this.Validate(e);
        this.GetPool<T>().Remove(e.Id);
    }

    /// <summary>
    ///     Ensures component <typeparamref name="T" /> exists on the given entity and returns a writable reference to it.
    ///     Validates the identity (Id + Version) before mutation/access.
    /// </summary>
    /// <typeparam name="T">Component type.</typeparam>
    /// <param name="e">Entity identity (Id + Version).</param>
    /// <param name="value">Initial value to add when the component is missing.</param>
    /// <returns>Writable reference to the component stored on the entity.</returns>
    /// <exception cref="InvalidOperationException">Thrown if the identity is invalid.</exception>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public ref T Ensure<T>(Entity e, in T value = default) where T : struct
    {
        this.Validate(e);

        ComponentPool<T> pool = this.GetPool<T>();
        int id = e.Id;

        if (!pool.Has(id))
        {
            pool.Add(id, value);
        }

        return ref pool.GetRef(id);
    }

    /// <summary>
    ///     Destroys the given entity, removes all of its components, and recycles the ID. Existing handles become
    ///     invalid, also after the ID is reused.
    /// </summary>
    /// <param name="e">Entity to destroy. Must be a valid handle.</param>
    public void DestroyEntity(in Entity e)
    {
        this.Validate(e);
        foreach (IComponentPool? pool in this.pools)
        {
            pool?.Remove(e.Id);
        }

        this.states[e.Id] = EntityState.Free;
        this.freeIds.Add(e.Id);
    }

    /// <summary>
    ///     Returns whether the given (id, version) pair refers to a currently live entity.
    /// </summary>
    public bool IsAlive(int id, int version)
    {
        return id < this.states.Length && this.states[id] == EntityState.Alive && this.versions[id] == version;
    }

    /// <summary>
    ///     Returns the typed component pool for <typeparamref name="T" />, creating it on first use.
    /// </summary>
    internal ComponentPool<T> GetPool<T>() where T : struct
    {
        return this.FindPool(ComponentId.Of<T>()) is { } pool ? (ComponentPool<T>)pool : this.CreatePool<T>();
    }

    /// <summary>
    ///     Returns the pool for a component, or <c>null</c> if no entity ever had it.
    /// </summary>
    /// <param name="component">Number of the component type.</param>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    internal IComponentPool? FindPool(ComponentId component)
    {
        IComponentPool?[] all = this.pools;
        return (uint)component.Value < (uint)all.Length ? all[component.Value] : null;
    }

    private ComponentPool<T> CreatePool<T>() where T : struct
    {
        int id = ComponentId.Of<T>().Value;
        if (id >= this.pools.Length)
        {
            Array.Resize(ref this.pools, Math.Max(id + 1, this.pools.Length * 2));
        }

        ComponentPool<T> pool = new(this.states.Length);
        this.pools[id] = pool;
        return pool;
    }

    /// <summary>
    ///     Tries to get the current version for a live entity ID without constructing a handle.
    /// </summary>
    /// <param name="id">Entity ID.</param>
    /// <param name="version">Current version if the entity is alive, or 0 otherwise.</param>
    /// <returns><c>true</c> if the entity is alive; otherwise <c>false</c>.</returns>
    internal bool TryGetEntityVersion(int id, out int version)
    {
        if (id < this.states.Length && this.states[id] == EntityState.Alive)
        {
            version = this.versions[id];
            return true;
        }

        version = 0;
        return false;
    }

    /// <summary>
    ///     Pops a recycled entity ID from the free list (LIFO).
    /// </summary>
    private int PopFreeId()
    {
        int i = this.freeIds[^1];
        this.freeIds.RemoveAt(this.freeIds.Count - 1);
        return i;
    }

    /// <summary>
    ///     Ensures internal arrays can address the given entity ID, growing capacities if needed,
    ///     and updates all existing pools to the new entity capacity.
    /// </summary>
    private void EnsureCapacityForId(int id)
    {
        int needed = id + 1;
        if (needed <= this.states.Length)
        {
            return;
        }

        int newCap = Math.Max(needed, Math.Max(4, this.states.Length * 2));
        Array.Resize(ref this.states, newCap);
        Array.Resize(ref this.versions, newCap);
        foreach (IComponentPool? pool in this.pools)
        {
            pool?.EnsureEntityCapacity(newCap);
        }
    }

    /// <summary>
    ///     Adds a new resource of type <typeparamref name="T" /> with the specified initial value.
    /// </summary>
    /// <typeparam name="T">The resource type. Only one instance per type can be stored.</typeparam>
    /// <param name="value">The initial value of the resource.</param>
    /// <exception cref="InvalidOperationException">
    ///     Thrown when a resource of type <typeparamref name="T" /> is already registered.
    /// </exception>
    public void AddResource<T>(T value) where T : struct
    {
        Type type = typeof(T);

        if (this.resources.ContainsKey(type))
        {
            throw new InvalidOperationException($"Type {type} already registered.");
        }

        this.resources[type] = new BoxedRes<T>(value);
    }

    /// <summary>
    ///     Adds a resource of type <typeparamref name="T" /> or updates the existing value if one is already registered.
    /// </summary>
    /// <typeparam name="T">The resource type.</typeparam>
    /// <param name="value">The value to store.</param>
    public void AddOrUpdateResource<T>(T value) where T : struct
    {
        Type type = typeof(T);

        if (this.resources.ContainsKey(type))
        {
            ref T res = ref this.GetResource<T>();
            res = value;
        }
        else
        {
            this.resources[type] = new BoxedRes<T>(value);
        }
    }

    /// <summary>
    ///     Gets a mutable reference to the resource of type <typeparamref name="T" />.
    /// </summary>
    /// <typeparam name="T">The resource type.</typeparam>
    /// <returns>
    ///     A reference to the stored resource. Mutating the returned value updates the stored instance.
    /// </returns>
    /// <exception cref="KeyNotFoundException">
    ///     Thrown when no resource of type <typeparamref name="T" /> is registered.
    /// </exception>
    public ref T GetResource<T>() where T : struct
    {
        if (!this.resources.TryGetValue(typeof(T), out object? obj))
        {
            throw new KeyNotFoundException($"Type {typeof(T)} not found.");
        }

        return ref ((BoxedRes<T>)obj).Value;
    }

    /// <summary>
    ///     Attempts to get the resource of type <typeparamref name="T" />.
    /// </summary>
    /// <typeparam name="T">The resource type.</typeparam>
    /// <param name="value">
    ///     When this method returns, contains a copy of the resource if found; otherwise, the default value of
    ///     <typeparamref name="T" />.
    /// </param>
    /// <returns>
    ///     <see langword="true" /> if the resource exists; otherwise, <see langword="false" />.
    /// </returns>
    /// <remarks>
    ///     This method returns a copy of the resource. Use <see cref="GetResource{T}" /> to obtain a mutable reference.
    /// </remarks>
    public bool TryGetResource<T>(out T value) where T : struct
    {
        if (this.resources.TryGetValue(typeof(T), out object? obj))
        {
            value = ((BoxedRes<T>)obj).Value;
            return true;
        }

        value = default;
        return false;
    }

    /// <summary>
    ///     Removes the resource of type <typeparamref name="T" />, if it exists.
    /// </summary>
    /// <typeparam name="T">The resource type.</typeparam>
    public void RemoveResource<T>() where T : struct
    {
        this.resources.Remove(typeof(T));
    }

    /// <summary>
    ///     Determines whether a resource of type <typeparamref name="T" /> is registered.
    /// </summary>
    /// <typeparam name="T">The resource type.</typeparam>
    /// <returns>
    ///     <see langword="true" /> if a resource of the specified type exists; otherwise, <see langword="false" />.
    /// </returns>
    public bool ContainsResource<T>() where T : struct
    {
        return this.resources.ContainsKey(typeof(T));
    }

    /// <summary>
    ///     Adds a new state of type <typeparamref name="T" /> with the specified initial value.
    /// </summary>
    /// <typeparam name="T">The resource type. Only one instance per type can be stored.</typeparam>
    /// <param name="value">The initial value of the resource.</param>
    /// <exception cref="InvalidOperationException">
    ///     Thrown when a resource of type <typeparamref name="T" /> is already registered.
    /// </exception>
    public void AddState<T>(T value) where T : Enum
    {
        Type type = typeof(State<T>);

        if (this.resources.ContainsKey(type))
        {
            throw new InvalidOperationException($"Type {type} already registered.");
        }

        this.resources[type] = new BoxedRes<State<T>>(new State<T>(value));
    }

    /// <summary>
    ///     Removes the state of type <typeparamref name="T" />, if it exists.
    /// </summary>
    /// <typeparam name="T">The state type.</typeparam>
    public void RemoveState<T>() where T : Enum
    {
        this.resources.Remove(typeof(State<T>));
    }

    /// <summary>
    ///     Gets a mutable reference to the state of type <typeparamref name="T" />.
    /// </summary>
    /// <typeparam name="T">The state type.</typeparam>
    /// <returns>
    ///     A reference to the stored state. Mutating the returned value updates the stored instance.
    /// </returns>
    /// <exception cref="KeyNotFoundException">
    ///     Thrown when no resource of type <typeparamref name="T" /> is registered.
    /// </exception>
    public ref State<T> GetState<T>() where T : Enum
    {
        if (!this.resources.TryGetValue(typeof(State<T>), out object? obj))
        {
            throw new KeyNotFoundException($"Type {typeof(State<T>)} not found.");
        }

        return ref ((BoxedRes<State<T>>)obj).Value;
    }


    private class BoxedRes<T>(T value)
        where T : struct
    {
        public T Value = value;
    }
}