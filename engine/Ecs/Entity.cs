namespace Engine.Ecs;

public readonly struct Entity : IEquatable<Entity>
{
    /// Version in the upper half and ID in the lower half, so that both are compared at once.
    private readonly ulong value;

    /// <summary>
    ///     Numeric identifier within the world.
    /// </summary>
    public int Id => (int)this.value;

    /// <summary>
    ///     Version counter used to invalidate stale handles when entities are destroyed and IDs recycled.
    /// </summary>
    public int Version => (int)(this.value >> 32);

    /// <summary>
    ///     Creates a new entity identity. Internal: use <see cref="World.CreateEntity" /> to obtain valid values.
    /// </summary>
    internal Entity(int id, int version)
    {
        this.value = ((ulong)(uint)version << 32) | (uint)id;
    }

    /// <summary>
    ///     Returns whether this entity identity is equal to another.
    /// </summary>
    /// <param name="other">Other entity.</param>
    /// <returns><c>true</c> if both Id and Version match; otherwise <c>false</c>.</returns>
    public bool Equals(Entity other)
    {
        return this.value == other.value;
    }

    public static bool operator ==(Entity left, Entity right)
    {
        return left.Equals(right);
    }

    public static bool operator !=(Entity left, Entity right)
    {
        return !left.Equals(right);
    }

    /// <summary>
    ///     Returns whether this entity identity is equal to another object.
    /// </summary>
    /// <param name="obj">Object to compare.</param>
    /// <returns><c>true</c> if the object is an <see cref="Entity" /> with same Id and Version.</returns>
    public override bool Equals(object? obj)
    {
        return obj is Entity other && this.Equals(other);
    }

    /// <summary>
    ///     Returns a hash code combining Id and Version.
    /// </summary>
    /// <returns>Hash code.</returns>
    public override int GetHashCode()
    {
        return this.value.GetHashCode();
    }

    /// <summary>
    ///     Returns a readable representation of the entity.
    /// </summary>
    /// <returns>String representation.</returns>
    public override string ToString()
    {
        return $"Entity(Id={this.Id}, Version={this.Version})";
    }
}