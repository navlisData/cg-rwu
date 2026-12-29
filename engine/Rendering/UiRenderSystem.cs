using System.Drawing;

using Engine.Ecs;
using Engine.Ecs.Querying;
using Engine.Ecs.Systems;

using engine.TextureProcessing;

using OpenTK.Mathematics;

namespace engine.Rendering;

/// <summary>
///     Draws every entity with a <see cref="UiTransform" /> and a <see cref="Sprite" /> or
///     <see cref="StaticTextTexture" />.
/// </summary>
internal sealed class UiRenderSystem(SpriteBatch batch) : BaseSystem
{
    private static readonly Query Query = new QueryBuilder()
        .With<UiTransform>()
        .WithAny<Sprite, StaticTextTexture>()
        .Without<Hidden>()
        .Build();

    private static readonly Comparison<Entity> ById = static (a, b) => a.Id.CompareTo(b.Id);

    private readonly List<Entity> elements = [];

    public override void Run(WorldView world)
    {
        Vector2 viewport = world.GetResource<Camera2D>().Viewport;
        Vector2 stretch = world.GetResource<RenderSettings>().UiReferenceResolution is { } reference
            ? Vector2.Divide(viewport, reference)
            : Vector2.One;
        AssetStore assets = world.GetResource<AssetStore>();

        this.elements.Clear();
        foreach (Entity e in Query.AsEnumerator(world))
        {
            this.elements.Add(e);
        }

        this.elements.Sort(ById);

        batch.Begin(Matrix4.CreateOrthographicOffCenter(0f, viewport.X, viewport.Y, 0f, -1f, 1f));
        foreach (Entity e in this.elements)
        {
            ref UiTransform transform = ref world.Get<UiTransform>(e);
            Vector2 scale = transform.ScaleMode switch
            {
                UiScaleMode.Stretch => stretch,
                UiScaleMode.Uniform => new Vector2(MathF.Min(stretch.X, stretch.Y)),
                _ => Vector2.One
            };
            Vector2 position = (viewport * transform.Anchor) + (transform.Offset * scale);
            Vector2 size = transform.Size * scale;

            if (world.Has<Sprite>(e))
            {
                ref Sprite sprite = ref world.Get<Sprite>(e);
                batch.Draw(assets.GetTextureById(sprite.Frame.SpriteSheetId), sprite.Frame.RectPx,
                    Quad.OnScreen(position, size, sprite.Frame.Pivot), sprite.Tint ?? Color4.Black,
                    sprite.Tint.HasValue ? 1f : 0f);
            }
            else
            {
                ref StaticTextTexture text = ref world.Get<StaticTextTexture>(e);
                batch.Draw(text.Texture, new RectangleF(0f, 0f, text.Size.X, text.Size.Y),
                    Quad.OnScreen(position, size, text.Pivot), Color4.Black, 0f);
            }
        }

        batch.Flush();
    }
}
