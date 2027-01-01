using engine.Control;

using Engine.Ecs;
using Engine.Ecs.Systems;

using engine.Rendering;

using unnamed.Enums;

namespace unnamed.systems;

public sealed class CameraInputSystem : BaseSystem
{
#if DEBUG
    private bool rotationLocked;
#endif

    public override void Run(WorldView world)
    {
        ref Input<GameAction> input = ref world.GetResource<Input<GameAction>>();
        ref Camera2D camera = ref world.GetResource<Camera2D>();

        camera.Zoom *= (float)Math.Pow(1.1f, input.Scroll);
        camera.Zoom = Math.Clamp(camera.Zoom, 0.01f, 5.0f);

#if DEBUG
        this.Rotate(ref camera, input);
#endif
    }

#if DEBUG
    private void Rotate(ref Camera2D camera, Input<GameAction> input)
    {
        bool cwDown = input.IsHeld(GameAction.RotateCameraCw);
        bool ccwDown = input.IsHeld(GameAction.RotateCameraCcw);
        bool resetChordDown = cwDown && ccwDown;

        if (resetChordDown)
        {
            camera.Rotation = 0f;
            this.rotationLocked = true;
        }

        if (this.rotationLocked)
        {
            if (!cwDown && !ccwDown)
            {
                this.rotationLocked = false;
            }

            return;
        }

        float direction = (cwDown ? 0.1f : 0f) + (ccwDown ? -0.1f : 0f);
        camera.Rotation += direction;
    }
#endif
}
