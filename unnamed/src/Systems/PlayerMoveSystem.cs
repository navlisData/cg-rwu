using Engine;
using Engine.Control;

using Engine.Ecs;
using Engine.Ecs.Systems;

using OpenTK.Mathematics;

using Unnamed.Components.General;
using Unnamed.Components.Physics;
using Unnamed.Components.Tags;
using Unnamed.Enums;
using Unnamed.Resources;

namespace Unnamed.Systems;

/// <summary>
///     Accelerates the player in the held direction and slows them down otherwise.
/// </summary>
public sealed partial class PlayerMoveSystem : BaseSystem
{
    private const float Acceleration = 12f;
    private const float Friction = 8f;
    private const float MaxSpeed = 5f;

    [ForEach]
    [With<Player>]
    private static void Update(ref Velocity velocity, ref PlayerActionState state,
        [Resource] in Input<GameAction> input, [Resource] in ActionControlHandler<PlayerAction> actionHandler,
        [Resource] in Time time)
    {
        Vector2 direction = GetDirection(input);

        if (direction != Vector2.Zero)
        {
            actionHandler.TryUpdateAction(
                ref state.CurrentAction,
                ref state.RemainingTime,
                PlayerAction.Move,
                out bool success
            );

            velocity.Direction = direction;
            velocity.Speed = success ? MathF.Min(velocity.Speed + (Acceleration * time.Delta), MaxSpeed) : 0f;
        }
        else
        {
            actionHandler.TryUpdateAction(
                ref state.CurrentAction,
                ref state.RemainingTime,
                PlayerAction.Idle,
                out bool _
            );

            velocity.Speed *= MathF.Max(0f, 1f - (Friction * time.Delta));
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