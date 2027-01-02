using Engine.Control;

using Engine.Ecs;
using Engine.Ecs.Systems;

using Engine.Rendering;

using Engine.TextureProcessing;

using OpenTK.Windowing.Common;
using OpenTK.Windowing.Common.Input;
using OpenTK.Windowing.Desktop;

namespace Engine;

/// <summary>
///     Owns the window, the main loop and everything the engine needs in a world. The game adds its systems to
///     <see cref="Systems" /> and fills worlds with <see cref="Load" />.
/// </summary>
/// <remarks>
///     Every world has the resources <see cref="Time" />, <see cref="Window" />, <see cref="AssetStore" />,
///     <see cref="RenderSettings" />, <see cref="Camera2D" /> and <see cref="Particles" />. While systems run, it also
///     has <see cref="Input{TAction}" /> and an <see cref="Events{T}" /> of the triggered actions.
/// </remarks>
/// <typeparam name="TState">Enum that decides which systems run.</typeparam>
/// <typeparam name="TAction">Enum of everything the player can do.</typeparam>
public sealed class App<TState, TAction> : IDisposable
    where TState : struct, Enum
    where TAction : struct, Enum
{
    private readonly InputSystem<TAction> input;
    private readonly Renderer renderer;
    private readonly AppSettings<TAction> settings;
    private readonly GameWindow window;

    private bool isCursorVisible = true;
    private Action? pendingLoad;
    private World world = new();

    public App(AppSettings<TAction> settings)
    {
        this.settings = settings;
        this.window = new GameWindow(
            new GameWindowSettings { UpdateFrequency = 60 },
            new NativeWindowSettings
            {
                Title = settings.Title,
                ClientSize = settings.WindowSize,
                Vsync = VSyncMode.On,
                DepthBits = 24
            });
        this.window.UpdateFrame += this.Update;
        this.window.RenderFrame += this.Render;

        this.input = new InputSystem<TAction>(this.window, settings.Keys, settings.MouseButtons);
        this.renderer = new Renderer();
    }

    /// Shared by all worlds.
    public AssetStore Assets { get; } = new();

    /// Systems of the game. They run every frame in the order they were added.
    public SystemScheduler<TState> Systems { get; } = new();

    public void Dispose()
    {
        this.renderer.Dispose();
        this.Assets.Dispose();
        this.window.Dispose();
    }

    /// <summary>
    ///     Replaces the world with a new one, once all systems of the current frame have run.
    /// </summary>
    /// <param name="state">State the new world starts in, without running any enter or exit callbacks.</param>
    /// <param name="fill">Adds the entities and resources of the game. Those of the engine already exist.</param>
    public void Load(TState state, Action<World> fill)
    {
        this.pendingLoad = () =>
        {
            this.world = this.CreateWorld();
            this.world.AddState(state);
            fill(this.world);
        };
    }

    /// <summary>
    ///     Runs until the window is closed. Needs a call to <see cref="Load" /> first.
    /// </summary>
    public void Run()
    {
        if (this.pendingLoad is null)
        {
            throw new InvalidOperationException("There is no world to run, call Load first.");
        }

        this.ApplyChanges();
        this.window.Run();
    }

    private World CreateWorld()
    {
        World created = new();
        created.AddResource(new Time());
        created.AddResource(new Window { Size = this.window.ClientSize });
        created.AddResource(this.Assets);
        created.AddResource(new RenderSettings { UiReferenceResolution = this.settings.UiReferenceResolution });
        created.AddResource(new Particles(this.settings.MaxParticles));
        created.AddResource(new Camera2D
        {
            Zoom = 1f,
            OrthographicSize = 20f,
            Viewport = this.window.FramebufferSize
        });
        return created;
    }

    private void Update(FrameEventArgs args)
    {
        ref Time time = ref this.world.GetResource<Time>();
        time.Delta = (float)args.Time * time.Scale;
        this.world.GetResource<Window>().Size = this.window.ClientSize;
        this.world.GetResource<Camera2D>().Viewport = this.window.FramebufferSize;
        this.input.Run(this.world);

        this.Systems.Run(this.world);
        ParticleSystem.Update(this.world, time.Delta);

        this.ApplyChanges();
    }

    private void ApplyChanges()
    {
        // Filling a world may already request the next one.
        Action? load = this.pendingLoad;
        this.pendingLoad = null;
        load?.Invoke();

        Window requested = this.world.GetResource<Window>();
        if (requested.IsCursorVisible != this.isCursorVisible)
        {
            this.isCursorVisible = requested.IsCursorVisible;
            this.window.CursorState = this.isCursorVisible ? CursorState.Normal : CursorState.Confined;
            this.window.Cursor = this.isCursorVisible ? MouseCursor.Default : MouseCursor.Empty;
        }

        if (requested.IsClosing)
        {
            this.window.Close();
        }
    }

    private void Render(FrameEventArgs args)
    {
        this.renderer.Run(this.world);
        this.window.SwapBuffers();
    }
}