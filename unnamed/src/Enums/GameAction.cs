namespace unnamed.Enums;

/// <summary>
///     Everything that can be done with keys and mouse buttons, see <see cref="Utils.Controls" /> for which ones.
/// </summary>
public enum GameAction
{
    MoveUp,
    MoveRight,
    MoveDown,
    MoveLeft,
    Shoot,
    Pause,
    Continue,
    Quit,
#if DEBUG
    RotateCameraCw,
    RotateCameraCcw,
    DebugDamage,
    DebugHeal,
    DebugSetMaxHealth
#endif
}
