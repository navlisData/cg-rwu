using Engine.Ecs.Pools;

namespace Engine.Ecs.Querying;

/// <summary>
///     Stack-only enumerator over entities that match a given query (With / Without component constraints).
///     Uses a sparse-set pool with the smallest population as the iteration anchor to minimize work,
///     then validates each candidate against the remaining constraints.
/// </summary>
/// <remarks>
///     - Not thread-safe.
///     - This is a <c>ref struct</c> and therefore stack-only (cannot be boxed, captured, or stored on the heap).
///     - The underlying dense spans become invalid if structural modifications (add/remove/resize) occur
///     in any of the involved pools during enumeration.
/// </remarks>
public ref struct EntityEnumerator
{
    private readonly World world;
    private readonly ComponentId[] with;
    private readonly ComponentId[] without;
    private readonly ComponentId[][] withAny;
    private readonly ReadOnlySpan<int> anchorDense;

    private int i;

    /// <summary>
    ///     The entity at the current iterator position. Only valid after <see cref="MoveNext" /> returned <c>true</c>.
    /// </summary>
    public Entity Current { get; private set; }

    /// <summary>
    ///     Constructs an enumerator for the specified world and component constraints.
    /// </summary>
    /// <param name="world">The ECS world.</param>
    /// <param name="with">IDs of the components that must be present on the entity.</param>
    /// <param name="without">IDs of the components that must be absent on the entity.</param>
    /// <param name="withAny">Groups of component IDs, at least one of each group must be present on the entity.</param>
    /// <exception cref="InvalidOperationException">Thrown if an empty <see cref="with" /> parameter is provided.</exception>
    internal EntityEnumerator(World world, ComponentId[] with, ComponentId[] without, ComponentId[][] withAny)
    {
        this.world = world;
        this.with = with;
        this.without = without;
        this.withAny = withAny;

        if (with.Length == 0)
        {
            throw new InvalidOperationException("Query requires at least one With<T>().");
        }

        // Choose the smallest 'with' pool as the iteration anchor to reduce candidate checks.
        IComponentPool? best = null;
        foreach (ComponentId component in with)
        {
            IComponentPool? pool = this.world.FindPool(component);
            if (pool is null)
            {
                // No entity has this component.
                best = null;
                break;
            }

            if (best is null || pool.Count < best.Count)
            {
                best = pool;
            }
        }

        this.anchorDense = best is null ? default : best.DenseEntitySpan;
        this.i = -1;
        this.Current = default;
    }

    /// <summary>
    ///     Returns the enumerator itself. Enables <c>foreach</c> over the query.
    /// </summary>
    public readonly EntityEnumerator GetEnumerator()
    {
        return this;
    }

    /// <summary>
    ///     Advances the enumerator to the next entity that satisfies all constraints.
    /// </summary>
    /// <returns><c>true</c> if a matching entity was found; otherwise <c>false</c>.</returns>
    public bool MoveNext()
    {
        while (++this.i < this.anchorDense.Length)
        {
            int id = this.anchorDense[this.i];

            if (!this.Matches(id))
            {
                continue;
            }

            // Ensure the entity handle is valid at enumeration time.
            if (!this.world.TryGetEntityVersion(id, out int version))
            {
                continue;
            }

            this.Current = new Entity(id, version);
            return true;
        }

        return false;
    }

    private bool Matches(int id)
    {
        foreach (ComponentId component in this.with)
        {
            if (!this.Has(id, component))
            {
                return false;
            }
        }

        foreach (ComponentId component in this.without)
        {
            if (this.Has(id, component))
            {
                return false;
            }
        }

        foreach (ComponentId[] group in this.withAny)
        {
            bool match = false;

            foreach (ComponentId component in group)
            {
                if (!this.Has(id, component))
                {
                    continue;
                }

                match = true;
                break;
            }

            if (!match)
            {
                return false;
            }
        }

        return true;
    }

    private readonly bool Has(int id, ComponentId component)
    {
        return this.world.FindPool(component)?.Has(id) ?? false;
    }
}