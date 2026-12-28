namespace Engine.Ecs;

/// <summary>
///     Queue of structural changes: which entities exist and which components they have.
/// </summary>
/// <remarks>
///     Direct changes can move components in memory, which invalidates references to them and running queries. Queued
///     changes are safe at any time, but only visible after the scheduler has applied them, which it does after each
///     system. If a system throws, the changes it already queued are applied after the next one.
/// </remarks>
public sealed class Commands
{
    private readonly Queue<Command> queue = [];
    private readonly World world;

    internal Commands(World world)
    {
        this.world = world;
    }

    /// <summary>
    ///     Creates an entity. Other components can already refer to it, but it is not alive before
    ///     the changes are applied.
    /// </summary>
    public EntityCommands Create()
    {
        Entity e = this.world.ReserveEntity();
        this.queue.Enqueue(new Command(e, static (world, e) => world.Activate(e)));
        return new EntityCommands(this, e);
    }

    /// <summary>
    ///     Returns the commands for an entity that is alive or was just created with <see cref="Create" />.
    /// </summary>
    /// <exception cref="InvalidOperationException">Thrown for any other entity.</exception>
    public EntityCommands On(in Entity e)
    {
        if (!this.world.IsAliveOrReserved(e))
        {
            throw new InvalidOperationException($"{e} does not exist.");
        }

        return new EntityCommands(this, e);
    }

    /// <summary>
    ///     Applies all changes in the order they were queued. Changes to entities that were destroyed in the meantime are
    ///     skipped. If a change throws, it is dropped and the ones after it stay queued.
    /// </summary>
    /// <remarks>
    ///     Internal because it must not run during a query or while a system holds references to components.
    /// </remarks>
    internal void Apply()
    {
        while (this.queue.TryDequeue(out Command command))
        {
            command.Run(this.world, command.Entity);
        }
    }

    internal void Add<T>(in Entity e, in T value) where T : struct
    {
        Queue<T> values = this.world.GetPool<T>().Queued;

        // Every value needs its command, so nothing may fail between queueing the two.
        this.queue.EnsureCapacity(this.queue.Count + 1);
        values.Enqueue(value);
        this.queue.Enqueue(new Command(e, static (world, e) =>
        {
            // Also taken for destroyed entities, otherwise the next entity would get this value.
            T value = world.GetPool<T>().Queued.Dequeue();
            if (world.IsAlive(e))
            {
                world.Add(e, value);
            }
        }));
    }

    internal void Remove<T>(in Entity e) where T : struct
    {
        this.queue.Enqueue(new Command(e, static (world, e) =>
        {
            if (world.IsAlive(e))
            {
                world.Remove<T>(e);
            }
        }));
    }

    internal void Destroy(in Entity e)
    {
        this.queue.Enqueue(new Command(e, static (world, e) =>
        {
            if (world.IsAlive(e))
            {
                world.DestroyEntity(e);
            }
        }));
    }

    private readonly record struct Command(Entity Entity, Action<World, Entity> Run);
}

/// <summary>
///     Queues changes to a single entity, see <see cref="Commands" />.
/// </summary>
public readonly struct EntityCommands
{
    private readonly Commands commands;
    private readonly Entity entity;

    internal EntityCommands(Commands commands, in Entity entity)
    {
        this.commands = commands;
        this.entity = entity;
    }

    public Entity ToEntity()
    {
        return this.entity;
    }

    /// <summary>
    ///     Adds or overwrites a component.
    /// </summary>
    public EntityCommands Add<T>(in T value = default) where T : struct
    {
        this.commands.Add(this.entity, value);
        return this;
    }

    /// <summary>
    ///     Removes a component if present.
    /// </summary>
    public EntityCommands Remove<T>() where T : struct
    {
        this.commands.Remove<T>(this.entity);
        return this;
    }

    public void Destroy()
    {
        this.commands.Destroy(this.entity);
    }
}
