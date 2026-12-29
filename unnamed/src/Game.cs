using engine.Control;

using Engine.Ecs;
using Engine.Ecs.Querying;

using engine.Ecs.State;

using Engine.Ecs.Systems;

using engine.Rendering;

using engine.TextureProcessing;
using engine.TextureProcessing.Text;

using OpenTK.Mathematics;
using OpenTK.Windowing.Common;
using OpenTK.Windowing.Common.Input;
using OpenTK.Windowing.Desktop;

using unnamed.Components.General;
using unnamed.Components.UI;
using unnamed.Enums;
using unnamed.GameMap;
using unnamed.GameMap.MapGeneration;
using unnamed.Prefabs;
using unnamed.Resources;
using unnamed.systems;
using unnamed.Systems;
using unnamed.Systems.SystemScheduler;
using unnamed.Texture;
using unnamed.Texture.DigitTextures;
using unnamed.Texture.DirectedAction;
using unnamed.Texture.NonDirectionalAction;
using unnamed.Utils;

namespace unnamed;

public class Game : GameWindow
{
    private static readonly Vector2i ReferenceUiResolution = (500, 500);

    private static readonly NativeWindowSettings Settings = new()
    {
        Title = "Unnamed", Vsync = VSyncMode.On, ClientSize = ReferenceUiResolution, DepthBits = 24
    };

    /// Score digits are excluded because they share the textures of the <see cref="DigitTextureDatabase" />.
    private static readonly Query OwnedTextQuery = new QueryBuilder()
        .With<StaticTextTexture>()
        .Without<ScoreDigit>()
        .Build();

    private static readonly GameWindowSettings NativeSettings = new() { UpdateFrequency = 60 };
    private readonly CameraInputSystem cameraInputSystem;
    private readonly CameraSystem cameraSystem;
    private readonly CharacterVisualSystem characterVisualSystem;

    private readonly List<StaticSprite> deco = [];
    private readonly DestroyEntitySystem destroyEntitySystem;

    private readonly EnemyControlSystem enemyControlSystem;
    private readonly EnemyHealthBarSystem enemyHealthBarSystem;
    private readonly EntityCollisionDetectSystem entityCollisionDetectSystem;
    private readonly FadeAnimationSystem fadeAnimationSystem;
    private readonly FollowingSystem followSystem;
    private readonly HandleCollisionSystem handleCollisionSystem;
    private readonly HealthHudLayoutSystem healthLayoutSystem;

    // Health
    private readonly HealthHudSyncSystem healthSyncSystem;
    private readonly InputSystem<GameAction> inputSystem;
    private readonly LifespanSystem lifespanSystem;
    private readonly MoveSystem move;

    private readonly PlayerActionSystem playerActionSystem;
    private readonly PlayerAimSystem playerAimSystem;
    private readonly PlayerEntityCollisionSystem playerEntityCollisionSystem;
    private readonly PlayerMoveSystem playerMoveSystem;
    private readonly PlayerShootSystem playerShootSystem;
    private readonly PulseAnimationSystem pulseAnimationSystem;
    private readonly ScoreLayoutSystem scoreLayoutSystem;
    private readonly ScoreSyncSystem scoreSyncSystem;
    private readonly PlayerScoreDecaySystem playerScoreDecaySystem;

    private readonly SetToMousePositionSystem setToMousePositionSystem;
    private readonly SpawnerSystem spawnerSystem;
    private readonly SpriteAnimationSystem spriteAnimationSystem;

    private readonly StaticTextTextureFactory textFactoryLarge = new(
        Path.Combine(AppContext.BaseDirectory, "Assets", "Fonts", "flavina.regular.ttf"), 48f);

    private readonly StaticTextTextureFactory textFactoryMedium = new(
        Path.Combine(AppContext.BaseDirectory, "Assets", "Fonts", "flavina.regular.ttf"), 28f);

    private readonly SystemScheduler<GameState> updateScheduler = new();
    private readonly WindSystem windSystem;

    private Renderer renderer = null!;
    private World world = new();

    public Game() : base(NativeSettings, Settings)
    {
        // Rendering systems
        this.cameraSystem = new CameraSystem();
        this.followSystem = new FollowingSystem();
        this.spriteAnimationSystem = new SpriteAnimationSystem();

        // General systems
        this.characterVisualSystem =
            new CharacterVisualSystem();
        this.enemyHealthBarSystem = new EnemyHealthBarSystem();
        this.move = new MoveSystem();
        this.inputSystem = new InputSystem<GameAction>(this, Controls.KeyBindings, Controls.MouseBindings);
        this.playerAimSystem = new PlayerAimSystem();
        this.playerMoveSystem = new PlayerMoveSystem();
        this.playerShootSystem = new PlayerShootSystem();
        this.playerActionSystem = new PlayerActionSystem();
        this.setToMousePositionSystem = new SetToMousePositionSystem();
        this.cameraInputSystem = new CameraInputSystem();
        this.destroyEntitySystem = new DestroyEntitySystem();
        this.enemyControlSystem = new EnemyControlSystem();
        this.entityCollisionDetectSystem = new EntityCollisionDetectSystem();
        this.playerEntityCollisionSystem =
            new PlayerEntityCollisionSystem();
        this.handleCollisionSystem = new HandleCollisionSystem();
        this.healthSyncSystem = new HealthHudSyncSystem();
        this.healthLayoutSystem = new HealthHudLayoutSystem();
        this.pulseAnimationSystem = new PulseAnimationSystem();
        this.scoreLayoutSystem = new ScoreLayoutSystem();
        this.scoreSyncSystem = new ScoreSyncSystem();
        this.playerScoreDecaySystem = new PlayerScoreDecaySystem();
        this.spawnerSystem = new SpawnerSystem();
        this.lifespanSystem = new LifespanSystem();
        this.windSystem = new WindSystem();
        this.fadeAnimationSystem = new FadeAnimationSystem();
    }

    protected override void OnLoad()
    {
        base.OnLoad();
        AssetStore assetStore = new();
        GameSprites.Init(assetStore);

        this.renderer = new Renderer();

        this.ConfigureSchedulers();

        this.deco.AddRange(assetStore.Get(GameAssets.MapDecoration.Bricks));
        this.deco.AddRange(assetStore.Get(GameAssets.MapDecoration.Bushes));
        this.deco.AddRange(assetStore.Get(GameAssets.MapDecoration.Grass));
        this.deco.AddRange(assetStore.Get(GameAssets.MapDecoration.SmallStones));

        this.world.AddResource(assetStore);
        this.world.AddResource(new DigitTextureDatabase(this.textFactoryMedium));
        this.Reset(1, PlayerScoreConstants.InitialValue);
    }

    // INFO: Ideally we would only clear Entities and leave most Resources alone I guess (or even provide an api for partial entity drops)
    //       this preserves the resources that own GL objects at least
    private void Reset(int level, int score)
    {
        AssetStore assetStore = this.world.GetResource<AssetStore>();
        DigitTextureDatabase digitTextures = this.world.GetResource<DigitTextureDatabase>();

        foreach (Entity text in OwnedTextQuery.AsEnumerator(this.world))
        {
            this.world.Get<StaticTextTexture>(text).Texture.Dispose();
        }

        this.world = new World();
        this.world.AddResource(assetStore);
        this.world.AddResource(new RenderSettings { UiReferenceResolution = ReferenceUiResolution });
        this.world.AddResource(digitTextures);

        Map gameMap = new();
        gameMap.GenerateMap(
            this.world,
            new GraphBasedGenerator(), new SpriteMapper(assetStore),
            new Vector2i(-2, -2),
            new Vector2i(2, 2));

        gameMap.NextValidPosition(out Vector3 portalPosition);
        PrefabFactory.CreatePortal(
            this.world,
            portalPosition);

        gameMap.NextValidPosition(out Vector3 playerStartPosition);
        Entity player = PrefabFactory.CreatePlayer(
            this.world,
            playerStartPosition);

        gameMap.SpawnEntitiesRandomlyOnMap(this.world, 10,
            pos => PrefabFactory.CreateEnemy(this.world, pos, player, level));

        gameMap.SpawnEntitiesRandomlyOnMap(this.world, 10,
            pos => PrefabFactory.CreateMapDeco(this.world, pos + new Vector3(ShiftInTile(), ShiftInTile(), 0f),
                new Vector2(2f, 2f), this.deco[Random.Shared.Next(this.deco.Count)]), false);

        this.world.AddResource(gameMap);
        this.world.AddResource(new Camera2D
        {
            Zoom = 1f, OrthographicSize = 20f, Viewport = this.FramebufferSize, Position = playerStartPosition.Xy
        });
        this.world.AddResource(new Sun
        {
            ShadowDirection = new Vector2(0.6f, 1f), Strength = 0.35f, PixelsPerUnit = Map.PixelsPerUnit
        });
        this.world.AddResource(new SeeThrough
        {
            Target = player, Radius = 7f, PixelsPerUnit = Map.PixelsPerUnit
        });
        this.world.AddResource(new ActionControlHandler<PlayerAction>(PlayerActionExtensions.Priority));
        this.world.AddResource(new ActionControlHandler<EnemyAction>(EnemyActionExtensions.Priority));
        this.world.AddResource(new NonDirectionalActionDatabase());
        this.world.AddResource(new DirectedActionDatabase());
        this.world.AddResource(new Level(level));
        this.world.AddResource(new PlayerScore(score));
        this.world.AddResource(new PlayerScoreDecayTimer());
        this.world.AddState(GameState.InGame);

        this.CursorState = CursorState.Confined;
        this.Cursor = MouseCursor.Empty;

        PrefabFactory.CreateText(this.world, $"Level: {level}", Color4.White,
            this.textFactoryMedium, Pivot.TopLeft, UiAnchor.TopLeft, new Vector2(10, 32));

        PrefabFactory.CreateCrossHairSpawner(this.world,
            PrefabFactory.CreateCrossHair);
        return;

        float ShiftInTile()
        {
            return (Random.Shared.NextSingle() * Map.TileSize) - (Map.TileSize / 2);
        }
    }

    protected override void OnUpdateFrame(FrameEventArgs args)
    {
        base.OnUpdateFrame(args);
        this.world.AddOrUpdateResource(new DeltaTime((float)args.Time));
        this.world.AddOrUpdateResource(new WindowSize(this.ClientSize));
        this.inputSystem.Run(this.world);

        ref State<GameState> state = ref this.world.GetState<GameState>();
        GameState currentState = state.Current();

        foreach (GameAction action in this.world.GetResource<Events<GameAction>>())
        {
            switch (action, currentState)
            {
                case (GameAction.Quit, _):
                    this.Close();
                    break;
                case (GameAction.Continue, GameState.Lost or GameState.Won):
                case (GameAction.Pause, GameState.Paused):
                    state.QueueChange(GameState.InGame);
                    break;
                case (GameAction.Pause, GameState.InGame):
                    state.QueueChange(GameState.Paused);
                    break;
            }
        }

        this.updateScheduler.Run(currentState, this.world);
        this.UpdateGameState(ref state);
    }

    protected override void OnRenderFrame(FrameEventArgs args)
    {
        base.OnRenderFrame(args);
        this.renderer.Run(this.world);
        this.SwapBuffers();
    }

    private void ConfigureSchedulers()
    {
        this.updateScheduler
            .DuringGameplay(this.cameraInputSystem.Run)
            .DuringGameplay(this.setToMousePositionSystem.Run)
            .DuringGameplay(this.healthLayoutSystem.Run)
            .DuringGameplay(this.playerAimSystem.Run)
#if DEBUG
            .DuringGameplay(new DebugInputSystem().Run)
#endif
            .DuringGameplay(this.playerMoveSystem.Run)
            .DuringGameplay(this.playerShootSystem.Run)
            .DuringGameplay(this.playerActionSystem.Run)
            .DuringGameplay(this.followSystem.Run)
            .DuringGameplay(this.cameraSystem.Run)
            .DuringGameplay(this.enemyControlSystem.Run)
            .DuringGameplay(this.characterVisualSystem.Run)
            .DuringGameplay(this.spriteAnimationSystem.Run)
            .DuringGameplay(this.spawnerSystem.Run)
            .DuringGameplay(this.windSystem.Run)
            .DuringGameplay(this.move.Run)
            .DuringGameplay(this.entityCollisionDetectSystem.Run)
            .DuringGameplay(this.playerEntityCollisionSystem.Run)
            .DuringGameplay(this.handleCollisionSystem.Run)
            .DuringGameplay(this.enemyHealthBarSystem.Run)
            .DuringGameplay(this.healthSyncSystem.Run)
            .DuringGameplay(this.pulseAnimationSystem.Run)
            .DuringGameplay(this.playerScoreDecaySystem.Run)
            .DuringGameplay(this.scoreLayoutSystem.Run)
            .DuringGameplay(this.scoreSyncSystem.Run)
            .Always(this.fadeAnimationSystem.Run)
            .DuringGameplay(this.lifespanSystem.Run)
            .DuringGameplay(this.destroyEntitySystem.Run);
    }

    private void UpdateGameState(ref State<GameState> state)
    {
        if (!state.HasChanged(out GameState currentState, out GameState nextState))
        {
            return;
        }

        switch (nextState)
        {
            case GameState.Lost:
                {
                    this.world.GetResource<RenderSettings>().HideWorld = true;
                    PrefabFactory.CreateCenteredText(this.world, "You've died\n\nPress Space to restart", Color4.Red,
                        this.textFactoryLarge);
                    this.world.GetResource<Level>().Value = 1;
                    this.world.GetResource<PlayerScore>().Value = PlayerScoreConstants.InitialValue;
                }
                break;
            case GameState.Won:
                {
                    this.world.GetResource<RenderSettings>().HideWorld = true;
                    PrefabFactory.CreateCenteredText(this.world,
                        "You've reached the end of this level.\nPress Space to continue",
                        Color4.Green, this.textFactoryLarge);
                    this.world.GetResource<Level>().Value += 1;
                    ;
                }
                break;
            case GameState.InGame:
                {
                    if (currentState.Equals(GameState.Lost) || currentState.Equals(GameState.Won))
                    {
                        this.Reset(this.world.GetResource<Level>(), this.world.GetResource<PlayerScore>());
                    }
                    else
                    {
                        this.CursorState = CursorState.Confined;
                        this.Cursor = MouseCursor.Empty;
                    }
                }
                break;
            case GameState.Paused:
                {
                    this.CursorState = CursorState.Normal;
                    this.Cursor = MouseCursor.Default;
                }
                break;
        }

        state.DoChange();
    }

    protected override void OnFramebufferResize(FramebufferResizeEventArgs e)
    {
        base.OnFramebufferResize(e);

        this.world.GetResource<Camera2D>().Viewport = new Vector2i(e.Width, e.Height);
    }

    protected override void OnUnload()
    {
        base.OnUnload();
        this.renderer.Dispose();
    }
}