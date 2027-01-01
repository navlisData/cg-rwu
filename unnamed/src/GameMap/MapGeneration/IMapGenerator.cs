using OpenTK.Mathematics;

namespace Unnamed.GameMap.MapGeneration;

public interface IMapGenerator
{
    /// <summary>
    ///     Fills the map with tiles.
    /// </summary>
    /// <returns>Good places to put something. The first one is meant for the portal.</returns>
    List<Vector2i> GenerateMap(in IntermediateMap map);
}