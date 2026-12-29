using OpenTK.Windowing.GraphicsLibraryFramework;

using Unnamed.Enums;

namespace Unnamed.Utils;

public static class Controls
{
    public static readonly Dictionary<Keys, GameAction> KeyBindings = new()
    {
        [Keys.W] = GameAction.MoveUp,
        [Keys.D] = GameAction.MoveRight,
        [Keys.S] = GameAction.MoveDown,
        [Keys.A] = GameAction.MoveLeft,
        [Keys.P] = GameAction.Pause,
        [Keys.Space] = GameAction.Continue,
        [Keys.Escape] = GameAction.Quit,
#if DEBUG
        [Keys.Q] = GameAction.RotateCameraCw,
        [Keys.E] = GameAction.RotateCameraCcw,
        [Keys.D1] = GameAction.DebugDamage,
        [Keys.D2] = GameAction.DebugHeal,
        [Keys.D3] = GameAction.DebugSetMaxHealth
#endif
    };

    public static readonly Dictionary<MouseButton, GameAction> MouseBindings = new()
    {
        [MouseButton.Left] = GameAction.Shoot
    };
}

public static class PlayerScoreConstants
{
    public const int InitialValue = 150;
    public const int ScoreLossPerTick = 5;
}