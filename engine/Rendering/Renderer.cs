using Engine.Ecs;

using OpenTK.Graphics.OpenGL4;
using OpenTK.Mathematics;

namespace Engine.Rendering;

/// <summary>
///     Draws a frame: the world, and the UI on top.
/// </summary>
/// <remarks>
///     In the world, positions decide what covers what. UI elements are drawn in the order of their entity IDs. That
///     order is the same every frame, but IDs are reused, so a newer element is not always on top.
///     <br />
///     Requires the resources <see cref="RenderSettings" />, <see cref="Camera2D" /> and
///     <see cref="TextureProcessing.AssetStore" />. <see cref="Sun" />, <see cref="SeeThrough" /> and
///     <see cref="Particles" /> are optional.
/// </remarks>
internal sealed class Renderer : IDisposable
{
    private readonly SpriteBatch batch = new();
    private readonly UiRenderSystem ui;
    private readonly WorldRenderSystem world;

    public Renderer()
    {
        this.ui = new UiRenderSystem(this.batch);
        this.world = new WorldRenderSystem(this.batch);
    }

    public void Dispose()
    {
        this.ui.Dispose();
        this.world.Dispose();
        this.batch.Dispose();
    }

    public void Run(World scene)
    {
        Vector2i viewport = scene.GetResource<Camera2D>().Viewport;
        if (viewport.X == 0 || viewport.Y == 0)
        {
            // The window is minimized.
            return;
        }

        // The previous frame may have failed halfway.
        this.batch.Discard();
        GL.BindFramebuffer(FramebufferTarget.Framebuffer, 0);

        GL.Viewport(0, 0, viewport.X, viewport.Y);
        GL.ClearColor(Color4.Black);

        // Clearing the depth buffer needs the mask.
        GL.DepthMask(true);
        GL.Clear(ClearBufferMask.ColorBufferBit | ClearBufferMask.DepthBufferBit);
        GL.BlendFunc(BlendingFactor.SrcAlpha, BlendingFactor.OneMinusSrcAlpha);

        if (!scene.GetResource<RenderSettings>().HideWorld)
        {
            this.world.Run(scene);
        }

        GL.Disable(EnableCap.DepthTest);
        GL.Enable(EnableCap.Blend);
        this.ui.Run(scene);
    }
}