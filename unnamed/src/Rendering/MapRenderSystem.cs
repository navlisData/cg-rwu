using Engine.Ecs;
using Engine.Ecs.Querying;
using Engine.Ecs.Systems;

using engine.Rendering;

using OpenTK.Mathematics;

using unnamed.Components.Map;
using unnamed.GameMap;

namespace unnamed.Rendering;

public class MapRenderSystem(int layer)
    : EntitySetSystem<RenderContext.RenderContext>(
        new QueryBuilder()
            .With<TileGrid>()
            .Build())
{
    protected override void Update(ref RenderContext.RenderContext ctx, EntityHandle e)
    {
        Vector2i chunkPosition = e.Get<GridPosition>();

        // One tile of margin to the bottom-left, because the pivot shifts tiles relative to their position.
        Vector2 bottomLeft = ((chunkPosition * Map.ChunkSize) - Vector2i.One).ToVector2() * Map.TileSize;
        Quad bounds = Quad.YUp(bottomLeft, new Vector2((Map.ChunkSize + 1) * Map.TileSize), Vector2.UnitY);
        if (!ctx.IsVisible(bounds))
        {
            return;
        }

        ref Tile[] tiles = ref e.Get<TileGrid>().Tiles;

        for (int y = 0; y < Map.ChunkSize; y++)
        {
            for (int x = 0; x < Map.ChunkSize; x++)
            {
                Tile tile = tiles[x + (y * Map.ChunkSize)];
                if (tile.SpriteLayer != layer || tile.Kind == TileKind.Empty)
                {
                    continue;
                }

                Vector2 position = ((chunkPosition * Map.ChunkSize) + new Vector2i(x, y)).ToVector2() * Map.TileSize;
                Quad quad = Quad.YUp(position, new Vector2(Map.TileSize), tile.Sprite.Pivot);

                ctx.Draw(tile.Sprite, quad);

                if (tile.OverlaySprite != null)
                {
                    ctx.Draw(tile.OverlaySprite, quad);
                }
            }
        }
    }
}