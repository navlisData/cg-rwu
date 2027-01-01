using Engine.Ecs;
using Engine.Ecs.Systems;

using OpenTK.Windowing.Desktop;
using OpenTK.Windowing.GraphicsLibraryFramework;

namespace engine.Control;

/// <summary>
///     Translates keys and mouse buttons into actions. Provides <see cref="Input{TAction}" /> and an
///     <see cref="Events{T}" /> of all actions triggered since the last run, so it has to run before all systems that
///     use them.
/// </summary>
/// <typeparam name="TAction">Enum of everything the player can do.</typeparam>
public sealed class InputSystem<TAction> : BaseSystem
    where TAction : struct, Enum
{
    private readonly Dictionary<MouseButton, TAction> buttons;
    private readonly HashSet<TAction> held = [];
    private readonly Dictionary<Keys, TAction> keys;
    private readonly NativeWindow window;

    /// Actions for the next run. They come from window events because polling misses keys that are pressed and released
    /// between two frames.
    private Events<TAction> pending = new();

    private Events<TAction> triggered = new();

    public InputSystem(NativeWindow window, Dictionary<Keys, TAction> keys, Dictionary<MouseButton, TAction> buttons)
    {
        this.window = window;
        this.keys = keys;
        this.buttons = buttons;

        window.KeyDown += e =>
        {
            if (!e.IsRepeat && keys.TryGetValue(e.Key, out TAction action))
            {
                this.pending.Send(action);
            }
        };
        window.MouseDown += e =>
        {
            if (buttons.TryGetValue(e.Button, out TAction action))
            {
                this.pending.Send(action);
            }
        };
    }

    public override void Run(World world)
    {
        this.held.Clear();
        foreach ((Keys key, TAction action) in this.keys)
        {
            if (this.window.KeyboardState.IsKeyDown(key))
            {
                this.held.Add(action);
            }
        }

        foreach ((MouseButton button, TAction action) in this.buttons)
        {
            if (this.window.MouseState.IsButtonDown(button))
            {
                this.held.Add(action);
            }
        }

        (this.triggered, this.pending) = (this.pending, this.triggered);
        this.pending.Clear();

        world.AddOrUpdateResource(this.triggered);
        world.AddOrUpdateResource(new Input<TAction>(
            this.held, this.window.MouseState.Position, this.window.MouseState.ScrollDelta.Y));
    }
}
