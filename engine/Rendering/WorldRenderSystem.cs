using System.Drawing;

using Engine.Ecs;
using Engine.Ecs.Querying;
using Engine.Ecs.Systems;

using engine.TextureProcessing;

using OpenTK.Graphics.OpenGL4;
using OpenTK.Mathematics;

namespace engine.Rendering;

/// <summary>
///     Draws every entity with a <see cref="Transform" /> and a <see cref="Sprite" /> or <see cref="Gauge" />, and all
///     <see cref="SpriteGroup" />s. What covers what only depends on where things are in the world.
/// </summary>
/// <remarks>
///     Requires the resources <see cref="Camera2D" /> and <see cref="AssetStore" />.
/// </remarks>
public sealed class WorldRenderSystem(SpriteBatch batch) : BaseSystem, IDisposable
{
    /// Distance of flat things to the surface below them.
    private const float SurfaceOffset = 0.05f;

    private static readonly Query SpriteQuery = new QueryBuilder()
        .With<Sprite>()
        .With<Transform>()
        .Without<Hidden>()
        .Build();

    private static readonly Query ShadowQuery = new QueryBuilder()
        .With<HasShadow>()
        .With<Sprite>()
        .With<Transform>()
        .Without<Hidden>()
        .Build();

    private static readonly Query GaugeQuery = new QueryBuilder()
        .With<Gauge>()
        .With<Transform>()
        .Without<Hidden>()
        .Build();

    private static readonly Query GroupQuery = new QueryBuilder().With<SpriteGroup>().Without<Hidden>().Build();

    private static readonly Color4 GaugeBackground = new(0f, 0f, 0f, 0.55f);
    private static readonly Color4 ShadowColor = new(0f, 0f, 0f, 0.35f);

    private static readonly Comparison<BlendedItem> BackToFront = static (a, b) => a.Order.CompareTo(b.Order);

    private readonly List<BlendedItem> blended = [];
    private readonly Dictionary<Texture2D, List<Item>> solid = [];
    private readonly Texture2D white = new([255, 255, 255, 255], 1, 1);

    /// Things that lie on a surface go first, because nothing can be between them and the surface.
    private enum Stage
    {
        Flat,
        Shadow,
        Standing
    }

    public void Dispose()
    {
        this.white.Dispose();
    }

    public override void Run(World world)
    {
        Matrix4 viewProjection = world.GetResource<Camera2D>().ViewProjection;
        AssetStore assets = world.GetResource<AssetStore>();

        batch.Begin(viewProjection, 0.5f);
        this.CollectGroups(world, assets);
        this.CollectSprites(world, assets);
        this.CollectShadows(world, assets);
        this.CollectGauges(world);

        // The depth buffer sorts solid sprites, so they can be grouped by texture.
        GL.Enable(EnableCap.DepthTest);
        GL.Clear(ClearBufferMask.DepthBufferBit);
        GL.Disable(EnableCap.Blend);
        foreach ((Texture2D texture, List<Item> items) in this.solid)
        {
            foreach (Item item in items)
            {
                batch.Draw(texture, item.Source, item.Quad, item.Color, item.BlendFactor);
            }

            items.Clear();
        }

        batch.Begin(viewProjection);
        GL.DepthMask(false);
        GL.Enable(EnableCap.Blend);
        this.blended.Sort(BackToFront);
        foreach (BlendedItem blendedItem in this.blended)
        {
            Item item = blendedItem.Item;
            batch.Draw(blendedItem.Texture, item.Source, item.Quad, item.Color, item.BlendFactor);
        }

        this.blended.Clear();
        batch.Flush();

        // Clearing the depth buffer also needs the mask.
        GL.DepthMask(true);
        GL.Disable(EnableCap.DepthTest);
    }

    private void CollectGroups(World world, in AssetStore assets)
    {
        foreach (Entity e in GroupQuery.AsEnumerator(world))
        {
            ref SpriteGroup group = ref world.Get<SpriteGroup>(e);
            if (!batch.IsVisible(group.Bounds))
            {
                continue;
            }

            foreach (PlacedSprite placed in group.Sprites)
            {
                this.AddSolid(assets.GetTextureById(placed.Sprite.SpriteSheetId),
                    new Item(placed.Sprite.RectPx, placed.Quad, Color4.Black, 0f));
            }
        }
    }

    private void CollectSprites(World world, in AssetStore assets)
    {
        foreach (Entity e in SpriteQuery.AsEnumerator(world))
        {
            ref Sprite sprite = ref world.Get<Sprite>(e);
            Quad quad = world.Get<Transform>(e).ToQuad(sprite.Frame.Pivot, sprite.IsFlat);
            quad = quad.TowardsViewer(sprite.IsFlat ? SurfaceOffset : DepthOffset(quad, e.Id));
            if (!batch.IsVisible(quad))
            {
                continue;
            }

            Texture2D texture = assets.GetTextureById(sprite.Frame.SpriteSheetId);
            Item item = new(sprite.Frame.RectPx, quad, sprite.Tint ?? Color4.Black, sprite.Tint.HasValue ? 1f : 0f);

            if (sprite.IsFlat)
            {
                this.AddBlended(texture, item, Stage.Flat, e.Id);
            }
            else if (texture.IsTranslucent || sprite.Tint.HasValue)
            {
                this.AddBlended(texture, item, Stage.Standing, e.Id);
            }
            else
            {
                this.AddSolid(texture, item);
            }
        }
    }

    // shortcut: always casts onto the ground at height 0, project along a light direction once there are several floors.
    private void CollectShadows(World world, in AssetStore assets)
    {
        foreach (Entity e in ShadowQuery.AsEnumerator(world))
        {
            ref Sprite sprite = ref world.Get<Sprite>(e);
            Transform transform = world.Get<Transform>(e);
            transform.Scale *= 0.75f;

            Quad quad = transform.ToQuad(sprite.Frame.Pivot, false);
            Vector3 position = new(transform.Position.X, transform.Position.Y, 0f);
            quad = new Quad(position + Cast(quad.Origin - position), Cast(quad.AxisX), Cast(quad.AxisY))
                .TowardsViewer(SurfaceOffset);

            if (batch.IsVisible(quad))
            {
                this.AddBlended(assets.GetTextureById(sprite.Frame.SpriteSheetId),
                    new Item(sprite.Frame.RectPx, quad, ShadowColor, 1f), Stage.Shadow, e.Id);
            }
        }

        return;

        static Vector3 Cast(Vector3 v)
        {
            return new Vector3(v.X + (0.6f * v.Z), v.Z, 0f);
        }
    }

    private void CollectGauges(World world)
    {
        foreach (Entity e in GaugeQuery.AsEnumerator(world))
        {
            ref Gauge gauge = ref world.Get<Gauge>(e);
            ref Transform transform = ref world.Get<Transform>(e);

            Vector2 size = new Vector2(transform.Size.X, 0.1f) * transform.Scale;
            Vector3 corner = transform.Position +
                             new Vector3(-size.X / 2f, 0f, (transform.Size.Y * transform.Scale) - (size.Y / 2f));

            Quad background = Quad.Standing(corner, size).TowardsViewer(SurfaceOffset);

            // Empties from left to right.
            Vector2 fillSize = size with { X = size.X * Math.Clamp(gauge.Fill, 0f, 1f) };
            Quad fill = Quad.Standing(corner + new Vector3(size.X - fillSize.X, 0f, 0f), fillSize)
                .TowardsViewer(2f * SurfaceOffset);

            RectangleF source = new(0f, 0f, 1f, 1f);
            this.AddBlended(this.white, new Item(source, background, GaugeBackground, 1f), Stage.Standing, e.Id);
            this.AddBlended(this.white, new Item(source, fill, gauge.Color, 1f), Stage.Standing, e.Id);
        }
    }

    private void AddSolid(Texture2D texture, in Item item)
    {
        if (!this.solid.TryGetValue(texture, out List<Item>? items))
        {
            this.solid[texture] = items = [];
        }

        items.Add(item);
    }

    private void AddBlended(Texture2D texture, in Item item, Stage stage, int id)
    {
        // Upright quads have the same Y everywhere. Flat ones lie next to each other, so any fixed order works.
        float distance = stage == Stage.Standing ? item.Quad.Origin.Y : 0f;
        this.blended.Add(new BlendedItem(texture, item, (stage, -distance, id)));
    }

    // shortcut: assumes the ground is at height 0, use the height of the floor below once there are several.
    private static float DepthOffset(in Quad quad, int id)
    {
        // Sprites with a centered pivot reach below their position, where the ground would hide them.
        float lowest = quad.Origin.Z + MathF.Min(0f, quad.AxisX.Z) + MathF.Min(0f, quad.AxisY.Z);
        float aboveGround = MathF.Max(0f, -lowest);

        // Without a fixed order, sprites at exactly the same depth would flicker.
        return aboveGround + ((id & 63) * 0.0002f);
    }

    private readonly record struct Item(RectangleF Source, Quad Quad, Color4 Color, float BlendFactor);

    private readonly record struct BlendedItem(
        Texture2D Texture,
        Item Item,
        (Stage Stage, float NegativeDistance, int Id) Order);
}
