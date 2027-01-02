using System.Drawing;

using Engine.Ecs;
using Engine.Ecs.Querying;
using Engine.Ecs.Systems;

using Engine.TextureProcessing;

using OpenTK.Graphics.OpenGL4;
using OpenTK.Mathematics;

namespace Engine.Rendering;

/// <summary>
///     Draws every entity with a <see cref="Transform" /> and a <see cref="Sprite" /> or <see cref="Gauge" />, and all
///     <see cref="SpriteGroup" />s. What covers or shades what only depends on where things are in the world.
/// </summary>
internal sealed class WorldRenderSystem(SpriteBatch batch) : BaseSystem, IDisposable
{
    /// Distance of flat things to the surface below them.
    private const float SurfaceOffset = 0.05f;

    private const float SolidAlphaCutoff = 0.5f;

    private static readonly Query SpriteQuery = new QueryBuilder()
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

    private static readonly Comparison<BlendedItem> BackToFront = static (a, b) => a.Order.CompareTo(b.Order);

    private readonly SolidItems casters = new();
    private readonly List<BlendedItem> flat = [];
    private readonly SolidItems obstacles = new();
    private readonly ParticleRenderer particleRenderer = new();
    private readonly ShadowMap shadowMap = new();
    private readonly SolidItems solid = new();
    private readonly List<BlendedItem> translucent = [];
    private readonly Texture2D white = new([255, 255, 255, 255], 1, 1);

    public void Dispose()
    {
        this.particleRenderer.Dispose();
        this.shadowMap.Dispose();
        this.white.Dispose();
    }

    public override void Run(WorldView world)
    {
        Camera2D camera = world.GetResource<Camera2D>();
        Matrix4 viewProjection = camera.ViewProjection;
        AssetStore assets = world.GetResource<AssetStore>();

        this.solid.Clear();
        this.obstacles.Clear();
        this.casters.Clear();
        this.flat.Clear();
        this.translucent.Clear();

        batch.Begin(viewProjection, SolidAlphaCutoff);
        this.CollectSolid(world, assets, this.solid, this.obstacles, static (in Quad quad) => !quad.IsEdgeOn);
        this.CollectBlended(world, assets);
        this.CollectGauges(world);

        // The depth buffer sorts solid sprites, so they can be grouped by texture.
        GL.Enable(EnableCap.DepthTest);
        GL.Disable(EnableCap.Blend);

        ShadowMap? shadows = null;
        if (world.TryGetResource(out Sun sun))
        {
            shadows = this.shadowMap;
            shadows.Begin(sun, camera, MathF.Max(this.solid.Highest, this.obstacles.Highest));
            batch.Begin(shadows.ViewProjection, SolidAlphaCutoff);

            // Nothing is below the ground, so it can't shade anything.
            this.CollectSolid(world, assets, this.casters, this.casters, static (in Quad quad) => quad.Highest > 0f);
            this.casters.Draw(batch);
            batch.Flush();
            ShadowMap.End(camera);
        }

        batch.Begin(viewProjection, SolidAlphaCutoff, shadows);
        this.solid.Draw(batch);
        batch.Begin(viewProjection, SolidAlphaCutoff, shadows, FindCutout(world));
        this.obstacles.Draw(batch);
        batch.Flush();

        bool hasParticles = world.TryGetResource(out Particles particles);
        if (hasParticles)
        {
            this.particleRenderer.Draw(particles.Buffer, viewProjection, false);
        }

        // Things that lie on a surface go first, because nothing can be between them and the surface.
        GL.DepthMask(false);
        GL.Enable(EnableCap.Blend);
        batch.Begin(viewProjection, 0f, shadows);
        this.DrawBlended(this.flat);
        batch.Flush();

        if (hasParticles)
        {
            this.particleRenderer.Draw(particles.Buffer, viewProjection, true);
        }

        // Mostly fire and gauges, which should stay bright in the shadow.
        batch.Begin(viewProjection);
        this.DrawBlended(this.translucent);
        batch.Flush();
    }

    private void DrawBlended(List<BlendedItem> items)
    {
        items.Sort(BackToFront);
        foreach (BlendedItem blended in items)
        {
            Item item = blended.Item;
            batch.Draw(blended.Texture, item.Source, item.Quad, item.Color, item.BlendFactor);
        }
    }

    private void CollectSolid(WorldView world, in AssetStore assets, SolidItems target, SolidItems obstacleTarget,
        QuadFilter isNeeded)
    {
        foreach (Entity e in GroupQuery.AsEnumerator(world))
        {
            ref SpriteGroup group = ref world.Get<SpriteGroup>(e);
            if (!batch.IsVisible(group.Bounds))
            {
                continue;
            }

            foreach ((StaticSprite sprite, Quad quad, bool isObstacle) in group.Sprites)
            {
                if (isNeeded(quad))
                {
                    (isObstacle ? obstacleTarget : target).Add(assets.GetTextureById(sprite.SpriteSheetId),
                        new Item(sprite.RectPx, quad, Color4.Black, 0f));
                }
            }
        }

        foreach (Entity e in SpriteQuery.AsEnumerator(world))
        {
            ref Sprite sprite = ref world.Get<Sprite>(e);
            Texture2D texture = assets.GetTextureById(sprite.Frame.SpriteSheetId);
            if (IsBlended(sprite, texture))
            {
                continue;
            }

            Quad quad = Place(world, e, sprite);
            if (batch.IsVisible(quad) && isNeeded(quad))
            {
                target.Add(texture, new Item(sprite.Frame.RectPx, quad, Color4.Black, 0f));
            }
        }
    }

    private void CollectBlended(WorldView world, in AssetStore assets)
    {
        foreach (Entity e in SpriteQuery.AsEnumerator(world))
        {
            ref Sprite sprite = ref world.Get<Sprite>(e);
            Texture2D texture = assets.GetTextureById(sprite.Frame.SpriteSheetId);
            if (!IsBlended(sprite, texture))
            {
                continue;
            }

            Quad quad = Place(world, e, sprite);
            if (!batch.IsVisible(quad))
            {
                continue;
            }

            Item item = new(sprite.Frame.RectPx, quad, sprite.Tint ?? Color4.Black, sprite.Tint.HasValue ? 1f : 0f);
            if (sprite.IsFlat)
            {
                // Flat sprites all lie at the same depth, so newer ones go on top of older ones.
                this.flat.Add(new BlendedItem(texture, item, (0f, e.Id)));
            }
            else
            {
                this.AddTranslucent(texture, item, e.Id);
            }
        }
    }

    private void CollectGauges(WorldView world)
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
            this.AddTranslucent(this.white, new Item(source, background, GaugeBackground, 1f), e.Id);
            this.AddTranslucent(this.white, new Item(source, fill, gauge.Color, 1f), e.Id);
        }
    }

    private void AddTranslucent(Texture2D texture, in Item item, int id)
    {
        // Upright quads have the same Y everywhere.
        this.translucent.Add(new BlendedItem(texture, item, (-item.Quad.Origin.Y, id)));
    }

    private static SpriteBatch.Cutout? FindCutout(WorldView world)
    {
        if (!world.TryGetResource(out SeeThrough seeThrough))
        {
            return null;
        }

        Entity target = seeThrough.Target;
        if (!world.IsAlive(target) || world.Has<Hidden>(target) || !world.Has<Sprite>(target) ||
            !world.Has<Transform>(target))
        {
            return null;
        }

        Vector3 center = Place(world, target, world.Get<Sprite>(target)).Bounds.Center;
        return new SpriteBatch.Cutout(world.Get<Transform>(target).Position, new Vector2(center.X, center.Y + center.Z),
            seeThrough.Radius, seeThrough.PixelsPerUnit);
    }

    private static bool IsBlended(in Sprite sprite, Texture2D texture)
    {
        return sprite.IsFlat || sprite.Tint.HasValue || texture.IsTranslucent;
    }

    private static Quad Place(WorldView world, Entity e, in Sprite sprite)
    {
        ref Transform transform = ref world.Get<Transform>(e);
        Quad quad = transform.ToQuad(sprite.Frame.Pivot, sprite.IsFlat);
        if (sprite.IsFlat)
        {
            return quad.TowardsViewer(SurfaceOffset);
        }

        // Sprites with a centered pivot reach below their position, where the ground could hide them.
        float belowPosition = MathF.Max(0f, transform.Position.Z - quad.Bounds.Min.Z);

        // Without a fixed order, sprites at exactly the same depth would flicker.
        return quad.TowardsViewer(belowPosition + ((e.Id & 63) * 0.0002f));
    }

    private delegate bool QuadFilter(in Quad quad);

    private readonly record struct Item(RectangleF Source, Quad Quad, Color4 Color, float BlendFactor);

    private readonly record struct BlendedItem(Texture2D Texture, Item Item, (float NegativeDistance, int Id) Order);

    /// <summary>
    ///     Groups items by texture, which keeps the number of draw calls low.
    /// </summary>
    private sealed class SolidItems
    {
        private readonly Dictionary<Texture2D, List<Item>> itemsByTexture = [];

        /// Height of the highest point.
        public float Highest { get; private set; }

        public void Add(Texture2D texture, in Item item)
        {
            if (!this.itemsByTexture.TryGetValue(texture, out List<Item>? items))
            {
                this.itemsByTexture[texture] = items = [];
            }

            items.Add(item);
            this.Highest = MathF.Max(this.Highest, item.Quad.Highest);
        }

        public void Draw(SpriteBatch batch)
        {
            foreach ((Texture2D texture, List<Item> items) in this.itemsByTexture)
            {
                foreach (Item item in items)
                {
                    batch.Draw(texture, item.Source, item.Quad, item.Color, item.BlendFactor);
                }
            }
        }

        public void Clear()
        {
            foreach (List<Item> items in this.itemsByTexture.Values)
            {
                items.Clear();
            }

            this.Highest = 0f;
        }
    }
}