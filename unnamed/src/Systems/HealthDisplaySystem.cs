using Engine.Ecs;
using Engine.Ecs.Systems;

using Engine.Rendering;

using Engine.TextureProcessing;

using Unnamed.Components.General;
using Unnamed.Components.UI;
using Unnamed.Enums;
using Unnamed.Utils.Health;

namespace Unnamed.Systems;

public sealed partial class HealthDisplaySystem : BaseSystem
{
    [ForEach]
    private static void Update(in Heart heart, ref Sprite sprite, EntityHandle e, WorldView world,
        [Resource] in AssetStore assetStore)
    {
        ref EntityStats stats = ref world.Get<EntityStats>(heart.Owner);
        if (heart.Index >= HeartStatusUtil.RequiredSlots(stats.MaxHealthUnits))
        {
            e.Commands.Add<Hidden>();
            return;
        }

        e.Commands.Remove<Hidden>();
        sprite.Frame = assetStore.Get(HeartStatusUtil.ComputeStatus(stats.Hitpoints, heart.Index).GetAsset());
    }
}