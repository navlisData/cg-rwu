using OpenTK.Mathematics;

namespace Unnamed.GameMap.MapGeneration;

public interface IMapGenerator
{
    List<Vector2i> GenerateMap(in IntermediateMap map);
}