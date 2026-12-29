using Engine.Ecs;
using Engine.Ecs.Systems;

using Engine.Rendering;

using OpenTK.Mathematics;

using Unnamed.Components.Physics;

namespace Unnamed.Systems;

public sealed partial class WindSystem : BaseSystem
{
    private const float WindSpeed = 0.1f;

    private static readonly Vector2 WindDirection = -Vector2.UnitY;

    [ForEach]
    [WithAny<Transform, UiTransform>]
    private static void Update(in InfluencedByWind wind, EntityHandle e)
    {
        Vector2 movement = WindDirection * WindSpeed * wind.Drag;

        if (e.Has<Transform>())
        {
            e.Get<Transform>().Position.Xy += movement;
        }
        else
        {
            e.Get<UiTransform>().Offset += movement;
        }
    }
}