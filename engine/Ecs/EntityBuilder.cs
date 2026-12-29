namespace Engine.Ecs;

/// <summary>
///     Adds components to an entity right after its creation, see <see cref="World.Create" />.
/// </summary>
public readonly struct EntityBuilder
{
    private readonly Entity entity;
    private readonly World world;

    internal EntityBuilder(World world, in Entity entity)
    {
        this.world = world;
        this.entity = entity;
    }

    public Entity ToEntity()
    {
        return this.entity;
    }

    /// <summary>
    ///     Adds or overwrites a component.
    /// </summary>
    public EntityBuilder Add<T>(in T value = default) where T : struct
    {
        this.world.Add(this.entity, value);
        return this;
    }
}
