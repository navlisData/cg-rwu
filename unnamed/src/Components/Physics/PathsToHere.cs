using OpenTK.Mathematics;

using Unnamed.GameMap;

namespace Unnamed.Components.Physics;

/// <summary>
///     The shortest way to this entity from every tile. One search is enough for everything
///     that <see cref="Follows" /> it.
/// </summary>
public struct PathsToHere
{
    private readonly float[] distances;
    private readonly NavigationGraph graph;
    private readonly int[] next;
    private readonly PriorityQueue<int, float> open = new();

    private Vector3 target;
    private int targetNode = -1;

    public PathsToHere(NavigationGraph graph)
    {
        this.graph = graph;
        this.distances = new float[graph.NodeCount];
        this.next = new int[graph.NodeCount];
        Array.Fill(this.distances, float.PositiveInfinity);
    }

    /// <summary>
    ///     Searches again only if the entity has reached another tile.
    /// </summary>
    public void MoveTo(Vector3 position)
    {
        this.target = position;
        if (!this.graph.TryGetNode(position, out int node) || node == this.targetNode)
        {
            return;
        }

        this.targetNode = node;
        this.Search();
    }

    /// <summary>
    ///     The walking distance to the entity, or infinity if there is no way.
    /// </summary>
    public readonly float DistanceFrom(Vector3 position)
    {
        // Distances between tiles ignore where on the tile something is.
        return this.graph.TryGetNode(position, out int node)
            ? MathF.Max(this.distances[node], this.StraightDistanceFrom(position))
            : float.PositiveInfinity;
    }

    public readonly float StraightDistanceFrom(Vector3 position)
    {
        return Vector3.Distance(position, this.target);
    }

    /// <summary>
    ///     Returns the furthest point on the way to the entity that can be reached in a straight line.
    ///     The entity must be reachable from the position.
    /// </summary>
    public readonly Vector3 NextPoint(Vector3 position, float halfWidth)
    {
        if (this.graph.IsClear(position, this.target, halfWidth) ||
            !this.graph.TryGetNode(position, out int node) || node == this.targetNode)
        {
            return this.target;
        }

        node = this.next[node];
        while (node != this.targetNode &&
               this.graph.IsClear(position, this.graph.CenterOf(this.next[node]), halfWidth))
        {
            node = this.next[node];
        }

        return this.graph.CenterOf(node);
    }

    // Dijkstra's algorithm, starting at the entity.
    private readonly void Search()
    {
        Array.Fill(this.distances, float.PositiveInfinity);
        this.distances[this.targetNode] = 0f;
        this.open.Enqueue(this.targetNode, 0f);

        while (this.open.TryDequeue(out int node, out float distance))
        {
            if (distance > this.distances[node])
            {
                continue;
            }

            foreach (NavigationGraph.Step step in this.graph.StepsFrom(node))
            {
                float total = distance + step.Length;
                if (total < this.distances[step.To])
                {
                    this.distances[step.To] = total;
                    this.next[step.To] = node;
                    this.open.Enqueue(step.To, total);
                }
            }
        }
    }
}