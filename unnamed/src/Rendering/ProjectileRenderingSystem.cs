using Engine.Ecs;
using Engine.Ecs.Querying;
using Engine.Ecs.Systems;

using OpenTK.Mathematics;

using unnamed.Components.Physics;
using unnamed.Components.Rendering;
using unnamed.Components.Tags;

namespace unnamed.Rendering;

public class ProjectileRenderingSystem() : EntitySetSystem<RenderContext.RenderContext>(
    new QueryBuilder()
        .With<Projectile>()
        .With<Sprite>()
        .With<Transform>()
        .Build())
{
    protected override void Update(ref RenderContext.RenderContext ctx, EntityHandle e)
    {
        ref Sprite sprite = ref e.Get<Sprite>();
        ref Transform transform = ref e.Get<Transform>();

        ctx.Draw(sprite.Frame, transform.ToQuad(sprite.Frame.Pivot));
    }
}