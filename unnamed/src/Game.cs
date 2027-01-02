using Engine;
using Engine.Control;

using Engine.Ecs;
using Engine.Ecs.State;
using Engine.Ecs.Systems;

using Engine.Rendering;

using Engine.TextureProcessing;

using OpenTK.Mathematics;

using Unnamed.Components.General;
using Unnamed.Enums;
using Unnamed.GameMap;
using Unnamed.GameMap.MapGeneration;
using Unnamed.Prefabs;
using Unnamed.Resources;
using Unnamed.Systems;
using Unnamed.Systems.SystemScheduler;
using Unnamed.Texture;
using Unnamed.Texture.DirectedAction;
using Unnamed.Texture.NonDirectionalAction;
using Unnamed.Utils;

namespace Unnamed;

public sealed class Game
{
    private readonly App<GameState, GameAction> app;

    public Game(App<GameState, GameAction> app)
    {
        this.app = app;
        GameSprites.Init(app.Assets);
        GameFonts.Init(app.Assets);
        this.AddSystems();
    }

    public void LoadLevel(int level, int score)
    {
        this.app.Load(GameState.InGame, world =>
        {
            Map gameMap = new();
            NavigationGraph graph = gameMap.GenerateMap(
                world,
                new GraphBasedGenerator(Random.Shared), new SpriteMapper(this.app.Assets),
                new Vector2i(-2, -2),
                new Vector2i(2, 2));

            gameMap.NextValidPosition(out Vector3 portalPosition);
            PrefabFactory.CreatePortal(
                world,
                portalPosition);

            gameMap.NextValidPosition(out Vector3 playerStartPosition);
            Entity player = PrefabFactory.CreatePlayer(
                world,
                playerStartPosition,
                graph);

            gameMap.SpawnEntitiesRandomlyOnMap(world, 10,
                pos => PrefabFactory.CreateEnemy(world, pos, player, level));

            AssetStore assets = this.app.Assets;
            StaticSprite[] deco =
            [
                .. assets.Get(GameAssets.MapDecoration.Bricks),
                .. assets.Get(GameAssets.MapDecoration.Bushes),
                .. assets.Get(GameAssets.MapDecoration.Grass),
                .. assets.Get(GameAssets.MapDecoration.SmallStones)
            ];
            gameMap.SpawnEntitiesRandomlyOnMap(world, 10,
                pos => PrefabFactory.CreateMapDeco(world, pos + new Vector3(ShiftInTile(), ShiftInTile(), 0f),
                    new Vector2(2f, 2f), deco[Random.Shared.Next(deco.Length)]), false);

            world.GetResource<Window>().IsCursorVisible = false;
            world.GetResource<Camera2D>().Position = playerStartPosition.Xy;

            world.AddResource(gameMap);
            world.AddResource(new Sun
            {
                ShadowDirection = new Vector2(0.6f, 1f),
                Strength = 0.35f,
                PixelsPerUnit = Map.PixelsPerUnit
            });
            world.AddResource(new SeeThrough
            {
                Target = player,
                Radius = 7f,
                PixelsPerUnit = Map.PixelsPerUnit
            });
            world.AddResource(new ActionControlHandler<PlayerAction>(PlayerActionExtensions.Priority));
            world.AddResource(new ActionControlHandler<EnemyAction>(EnemyActionExtensions.Priority));
            world.AddResource(new NonDirectionalActionDatabase());
            world.AddResource(new DirectedActionDatabase());
            world.AddResource(new Level(level));
            world.AddResource(new PlayerScore(score));
            world.AddResource(new PlayerScoreDecayTimer());

            PrefabFactory.CreateLevelText(world, level);
            PrefabFactory.CreateScoreText(world);
            PrefabFactory.CreateCrosshair(world);
        });
        return;

        static float ShiftInTile()
        {
            return (Random.Shared.NextSingle() * Map.TileSize) - (Map.TileSize / 2);
        }
    }

    private void AddSystems()
    {
        this.app.Systems
            .Always(this.HandleActions)
            .DuringGameplay(new CameraInputSystem().Run)
            .Always(new SetToMousePositionSystem().Run)
            .DuringGameplay(new HealthHudLayoutSystem().Run)
            .DuringGameplay(new PlayerAimSystem().Run)
#if DEBUG
            .DuringGameplay(new DebugInputSystem().Run)
#endif
            .DuringGameplay(new PlayerMoveSystem().Run)
            .DuringGameplay(new PlayerShootSystem().Run)
            .DuringGameplay(new PlayerActionSystem().Run)
            .DuringGameplay(new PathfindingSystem().Run)
            .DuringGameplay(new FollowingSystem().Run)
            .DuringGameplay(new CameraSystem().Run)
            .DuringGameplay(new EnemyControlSystem().Run)
            .DuringGameplay(new CharacterVisualSystem().Run)
            .DuringGameplay(new SpriteAnimationSystem().Run)
            .DuringGameplay(new MoveSystem().Run)
            .DuringGameplay(new TrailSystem().Run)
            .DuringGameplay(new EntityCollisionDetectSystem().Run)
            .DuringGameplay(new PlayerEntityCollisionSystem().Run)
            .DuringGameplay(new PortalSystem().Run)
            .DuringGameplay(new HandleCollisionSystem().Run)
            .DuringGameplay(new EnemyHealthBarSystem().Run)
            .DuringGameplay(new HealthHudSyncSystem().Run)
            .DuringGameplay(new PulseAnimationSystem().Run)
            .DuringGameplay(new PlayerScoreDecaySystem().Run)
            .DuringGameplay(new ScoreSystem().Run)
            .DuringGameplay(new DestroyEntitySystem().Run)
            .OnEnter(GameState.Paused, w => SetPaused(w, true))
            .OnExit(GameState.Paused, w => SetPaused(w, false))
            .OnEnter(GameState.Lost, w => ShowMessage(w, "You've died\n\nPress Space to restart", Color4.Red))
            .OnEnter(GameState.Won, w => ShowMessage(w,
                "You've reached the end of this level.\nPress Space to continue", Color4.Green));
    }

    private void HandleActions(WorldView world)
    {
        ref State<GameState> state = ref world.GetState<GameState>();

        foreach (GameAction action in world.GetResource<Events<GameAction>>())
        {
            switch (action, state.Current())
            {
                case (GameAction.Quit, _):
                    world.GetResource<Window>().IsClosing = true;
                    break;
                case (GameAction.Continue, GameState.Lost):
                    this.LoadLevel(1, PlayerScoreConstants.InitialValue);
                    return;
                case (GameAction.Continue, GameState.Won):
                    this.LoadLevel(world.GetResource<Level>() + 1, world.GetResource<PlayerScore>());
                    return;
                case (GameAction.Pause, GameState.Paused):
                    state.QueueChange(GameState.InGame);
                    break;
                case (GameAction.Pause, GameState.InGame):
                    state.QueueChange(GameState.Paused);
                    break;
            }
        }
    }

    private static void SetPaused(World world, bool isPaused)
    {
        world.GetResource<Time>().Scale = isPaused ? 0f : 1f;
        world.GetResource<Window>().IsCursorVisible = isPaused;
    }

    private static void ShowMessage(World world, string text, Color4 color)
    {
        world.GetResource<RenderSettings>().HideWorld = true;
        PrefabFactory.CreateMessage(world, text, color);
    }
}