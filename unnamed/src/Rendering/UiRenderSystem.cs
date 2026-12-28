using Engine.Ecs;
using Engine.Ecs.Querying;
using Engine.Ecs.Systems;

using engine.Rendering;

using OpenTK.Mathematics;

using unnamed.Components.Rendering;
using unnamed.Components.Tags;
using unnamed.Components.UI;

namespace unnamed.Rendering;

public class UiRenderSystem()
    : EntitySetSystem<RenderContext.RenderContext>(
        new QueryBuilder()
            .With<UiElement>()
            .WithAny<AbsoluteSize, UiReferenceSize>()
            .WithAny<AbsolutePosition, UiReferenceOffset>()
            .WithAny<Sprite, StaticTextTexture>()
            .Build())
{
    public override void Run(World world)
    {
        world.GetResource<RenderContext.RenderContext>().BeginUi(world.GetResource<Camera2D>().Viewport);
        base.Run(world);
    }

    protected override void Update(ref RenderContext.RenderContext ctx, EntityHandle e)
    {
        bool isReferenceUi =
            e.Has<UiReferenceOffset>() &&
            e.Has<UiReferenceSize>() &&
            e.Has<UiAnchor>() &&
            e.Has<UiScaleMode>();

        bool isAbsoluteUi =
            e.Has<AbsolutePosition>() &&
            e.Has<AbsoluteSize>();

        if (!isReferenceUi && !isAbsoluteUi)
        {
            return;
        }

        if (e.Has<Sprite>())
        {
            ref Sprite sprite = ref e.Get<Sprite>();
            Quad quad = Place(ref ctx, e, sprite.Frame.Pivot, isReferenceUi);

            if (sprite.Tint is { } tint)
            {
                ctx.Draw(sprite.Frame, quad, tint, 1f);
            }
            else
            {
                ctx.Draw(sprite.Frame, quad);
            }

            return;
        }

        if (e.Has<StaticTextTexture>())
        {
            ref StaticTextTexture text = ref e.Get<StaticTextTexture>();
            ctx.Draw(text, Place(ref ctx, e, text.Pivot, isReferenceUi));
        }
    }

    private static Quad Place(ref RenderContext.RenderContext ctx, EntityHandle e, Vector2 pivot, bool isReferenceUi)
    {
        return isReferenceUi
            ? ctx.PlaceReference(e.Get<UiReferenceOffset>(), e.Get<UiReferenceSize>(), pivot, e.Get<UiAnchor>(),
                e.Get<UiScaleMode>())
            : ctx.PlaceAbsolute(e.Get<AbsolutePosition>(), e.Get<AbsoluteSize>(), pivot);
    }
}