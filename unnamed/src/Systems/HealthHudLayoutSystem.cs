using Engine.Ecs;
using Engine.Ecs.Systems;

using engine.TextureProcessing;

using OpenTK.Mathematics;

using unnamed.Components.General;
using unnamed.Components.Rendering;
using unnamed.Components.Tags;
using unnamed.Components.UI;
using unnamed.Enums;
using unnamed.Prefabs;
using unnamed.Utils.Health;

namespace unnamed.systems;

public sealed partial class HealthHudLayoutSystem : BaseSystem
{
    private const int Gap = 8;
    private const int Margin = 10;

    [ForEach]
    [With<Player>]
    [With<HealthHudLayoutDirty>]
    private static void Update(in EntityStats stats, ref HudHearts hud, EntityHandle e, WorldView world,
        [Resource] in AssetStore assetStore)
    {
        int requiredSlots = Math.Max(0, HeartStatusUtil.RequiredSlots(stats.MaxHealthUnits));

        for (int i = hud.hearts.Length - 1; i >= requiredSlots; i--)
        {
            world.Commands.On(hud.hearts[i]).Destroy();
        }

        Array.Resize(ref hud.hearts, requiredSlots);

        StaticSprite emptyHeart = assetStore.Get(HeartStatus.Empty.GetAsset());
        for (int i = 0; i < requiredSlots; i++)
        {
            // Hearts never move, so only new slots need one.
            if (!world.IsAlive(hud.hearts[i]))
            {
                Vector2 offset = new(Margin + (i * (emptyHeart.RectPx.Width + Gap)), Margin);
                hud.hearts[i] = PrefabFactory.CreateHealthIndicator(world, emptyHeart, offset);
            }
        }

        e.Commands.Remove<HealthHudLayoutDirty>().Add<HealthHudVisualDirty>();
    }
}
