using Engine.Ecs;
using Engine.Ecs.Querying;
using Engine.Ecs.Systems;

using engine.Rendering;

using OpenTK.Mathematics;

using unnamed.Components.Physics;
using unnamed.Components.Rendering;
using unnamed.Components.Tags;

namespace unnamed.Rendering;

public class ShadowRenderSystem() : EntitySetSystem<RenderContext.RenderContext>(
    new QueryBuilder()
        .With<Sprite>()
        .With<Position>()
        .With<Transform>()
        .With<HasShadow>()
        .With<VisibleEntity>()
        .Without<Sleeping>()
        .Build())
{
    private readonly Color4 shadow = new(0f, 0f, 0f, 0.35f);
    private readonly Matrix2 shearMatrix = new(Vector2.UnitX, new Vector2(0.6f, 1f));

    protected override void Update(ref RenderContext.RenderContext ctx, EntityHandle e)
    {
        ref Sprite sprite = ref e.Get<Sprite>();
        Vector2 position = e.Get<Position>().ToWorldPosition();
        Transform transform = e.Get<Transform>();
        transform.Scale *= 0.75f;

        // Shear around the entity's position on the ground, so that the shadow of a lifted sprite is offset.
        Quad quad = transform.ToQuad(Vector2.Zero, sprite.Frame.Pivot).Transform(this.shearMatrix, position);

        ctx.Draw(sprite.Frame, quad, this.shadow, 1f);
    }
}