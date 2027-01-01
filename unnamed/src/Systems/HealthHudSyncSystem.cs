using Engine.Ecs;
using Engine.Ecs.Systems;

using engine.Rendering;

using engine.TextureProcessing;

using unnamed.Components.General;
using unnamed.Components.Rendering;
using unnamed.Components.Tags;
using unnamed.Enums;
using unnamed.Utils.Health;

namespace unnamed.systems;

public sealed partial class HealthHudSyncSystem : BaseSystem
{
    /// <summary>
    ///     Updates heart sprites for a single entity when the visuals are marked dirty.
    /// </summary>
    [ForEach]
    [With<HealthHudVisualDirty>]
    private static void Update(in EntityStats stats, in HudHearts hud, EntityHandle e, WorldView world,
        [Resource] in AssetStore assetStore)
    {
        int requiredSlots = HeartStatusUtil.RequiredSlots(stats.MaxHealthUnits);

        if (hud.hearts.Length < requiredSlots)
        {
            // Layout is out of date; request a layout refresh and retry on the next update.
            e.Commands.Add<HealthHudLayoutDirty>();
            return;
        }

        for (int i = 0; i < requiredSlots; i++)
        {
            EntityHandle heartHandle = world.Handle(hud.hearts[i]);

            if (!heartHandle.IsAlive())
            {
                e.Commands.Add<HealthHudLayoutDirty>();
                return;
            }

            HeartStatus status = HeartStatusUtil.ComputeStatus(stats.Hitpoints, i);
            ref Sprite sprite = ref heartHandle.Get<Sprite>();
            sprite.Frame = assetStore.Get(status.GetAsset());
        }

        e.Commands.Remove<HealthHudVisualDirty>();
    }
}