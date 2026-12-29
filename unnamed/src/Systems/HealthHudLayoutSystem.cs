using Engine.Ecs;
using Engine.Ecs.Systems;

using Engine.TextureProcessing;

using OpenTK.Mathematics;

using Unnamed.Components.General;
using Unnamed.Components.Rendering;
using Unnamed.Components.Tags;
using Unnamed.Components.UI;
using Unnamed.Enums;
using Unnamed.Prefabs;
using Unnamed.Utils.Health;

namespace Unnamed.Systems;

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

        for (int i = hud.Hearts.Length - 1; i >= requiredSlots; i--)
        {
            world.Commands.On(hud.Hearts[i]).Destroy();
        }

        Array.Resize(ref hud.Hearts, requiredSlots);

        StaticSprite emptyHeart = assetStore.Get(HeartStatus.Empty.GetAsset());
        for (int i = 0; i < requiredSlots; i++)
        {
            // Hearts never move, so only new slots need one.
            if (!world.IsAlive(hud.Hearts[i]))
            {
                Vector2 offset = new(Margin + (i * (emptyHeart.RectPx.Width + Gap)), Margin);
                hud.Hearts[i] = PrefabFactory.CreateHealthIndicator(world, emptyHeart, offset);
            }
        }

        e.Commands.Remove<HealthHudLayoutDirty>().Add<HealthHudVisualDirty>();
    }
}