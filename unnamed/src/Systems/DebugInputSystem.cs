#if DEBUG
using Engine.Ecs;
using Engine.Ecs.Systems;

using unnamed.Components.Tags;
using unnamed.Enums;
using unnamed.Utils.Health;

namespace unnamed.Systems;

/// <summary>
///     Changes the player's health with keys, to test the health bar.
/// </summary>
public sealed partial class DebugInputSystem : BaseSystem
{
    [ForEach]
    [With<Player>]
    private static void Update(EntityHandle player, [Resource] in Events<GameAction> actions)
    {
        foreach (GameAction action in actions)
        {
            switch (action)
            {
                case GameAction.DebugDamage:
                    player.AddDamage(2);
                    break;
                case GameAction.DebugHeal:
                    player.AddHealth(2);
                    break;
                case GameAction.DebugSetMaxHealth:
                    player.SetMaxHealthUnits(15);
                    break;
            }
        }
    }
}
#endif
