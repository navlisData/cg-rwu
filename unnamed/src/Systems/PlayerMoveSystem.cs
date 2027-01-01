using engine.Control;

using Engine.Ecs;
using Engine.Ecs.Querying;
using Engine.Ecs.Systems;

using OpenTK.Mathematics;

using unnamed.Components.General;
using unnamed.Components.Physics;
using unnamed.Components.Tags;
using unnamed.Enums;
using unnamed.Resources;

namespace unnamed.Systems;

/// <summary>
///     Accelerates the player in the held direction and slows them down otherwise.
/// </summary>
public sealed class PlayerMoveSystem : BaseSystem
{
    private const float Acceleration = 12f;
    private const float Friction = 8f;
    private const float MaxSpeed = 5f;

    private static readonly Query PlayerQuery = new QueryBuilder().With<Player>().Build();

    public override void Run(World world)
    {
        if (!PlayerQuery.TrySingle(world, out Entity player))
        {
            return;
        }

        float dt = world.GetResource<DeltaTime>();
        ref ActionControlHandler<PlayerAction> actionHandler =
            ref world.GetResource<ActionControlHandler<PlayerAction>>();
        ref Velocity velocity = ref world.Get<Velocity>(player);
        ref PlayerActionState state = ref world.Get<PlayerActionState>(player);
        Vector2 direction = GetDirection(world.GetResource<Input<GameAction>>());

        if (direction != Vector2.Zero)
        {
            actionHandler.TryUpdateAction(
                ref state.CurrentAction,
                ref state.RemainingTime,
                PlayerAction.Move,
                out bool success
            );

            velocity.Direction = direction;
            velocity.Speed = success ? MathF.Min(velocity.Speed + (Acceleration * dt), MaxSpeed) : 0f;
        }
        else
        {
            actionHandler.TryUpdateAction(
                ref state.CurrentAction,
                ref state.RemainingTime,
                PlayerAction.Idle,
                out bool _
            );

            velocity.Speed *= MathF.Max(0f, 1f - (Friction * dt));
            if (velocity.Speed < 0.001f)
            {
                velocity.Speed = 0f;
            }
        }
    }

    private static Vector2 GetDirection(Input<GameAction> input)
    {
        Vector2 direction = Vector2.Zero;
        if (input.IsHeld(GameAction.MoveLeft))
        {
            direction.X -= 1;
        }

        if (input.IsHeld(GameAction.MoveRight))
        {
            direction.X += 1;
        }

        if (input.IsHeld(GameAction.MoveUp))
        {
            direction.Y += 1;
        }

        if (input.IsHeld(GameAction.MoveDown))
        {
            direction.Y -= 1;
        }

        return direction;
    }
}
