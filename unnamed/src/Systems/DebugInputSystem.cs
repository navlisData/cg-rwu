#if DEBUG
using Engine.Ecs;
using Engine.Ecs.Querying;
using Engine.Ecs.Systems;

using unnamed.Components.Tags;
using unnamed.Enums;
using unnamed.Utils.Health;

namespace unnamed.Systems;

/// <summary>
///     Changes the player's health with keys, to test the health bar.
/// </summary>
public sealed class DebugInputSystem : BaseSystem
{
    private static readonly Query PlayerQuery = new QueryBuilder().With<Player>().Build();

    public override void Run(World world)
    {
        if (!PlayerQuery.TrySingle(world, out Entity e))
        {
            return;
        }

        EntityHandle player = world.Handle(e);
        foreach (GameAction action in world.GetResource<Events<GameAction>>())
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
