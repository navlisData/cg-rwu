using System.Drawing;

using engine.Rendering;
using engine.TextureProcessing;

using OpenTK.Mathematics;

using unnamed.Components.Rendering;
using unnamed.Components.UI;
using unnamed.Resources;
using unnamed.Texture;

namespace unnamed.Rendering.RenderContext;

/// <summary>
///     Connects the game's assets, camera and UI scaling to the engine's <see cref="SpriteBatch" />.
/// </summary>
public struct RenderContext(AssetStore assetStore, SpriteBatch batch, Vector2 uiReferenceResolution)
{
    private readonly StaticSprite fallbackSprite = assetStore.Get(GameAssets.FallBack.Default);

    private Vector2i viewport;

    /// <summary>
    ///     Following draws use world coordinates.
    /// </summary>
    public void BeginWorld(in Camera2D camera)
    {
        this.viewport = camera.Viewport;
        batch.Begin(camera.ViewProjection);
    }

    /// <summary>
    ///     Following draws use screen coordinates in pixels, with (0, 0) at the top-left.
    /// </summary>
    public void BeginUi()
    {
        batch.Begin(Matrix4.CreateOrthographicOffCenter(0f, this.viewport.X, this.viewport.Y, 0f, -1f, 1f));
    }

    public void EndFrame()
    {
        batch.Flush();
    }

    /// <inheritdoc cref="SpriteBatch.IsVisible" />
    public bool IsVisible(in Quad quad)
    {
        return batch.IsVisible(quad);
    }

    public void Dispose()
    {
        batch.Dispose();
    }

    public void Draw(StaticSprite sprite, in Quad quad)
    {
        this.Draw(sprite, quad, Color4.Black, 0f);
    }

    /// <inheritdoc cref="SpriteBatch.Draw" />
    public void Draw(StaticSprite sprite, in Quad quad, Color4 overrideColor, float blendFactor)
    {
        batch.Draw(assetStore.GetTextureById(sprite.SpriteSheetId), sprite.RectPx, quad, overrideColor, blendFactor);
    }

    public void Draw(in StaticTextTexture text, in Quad quad)
    {
        RectangleF source = new(0f, 0f, text.Size.X, text.Size.Y);
        batch.Draw(text.Texture, source, quad, Color4.Black, 0f);
    }

    public void DrawSolid(in Quad quad, Color4 color)
    {
        this.Draw(this.fallbackSprite, quad, color, 1f);
    }

    /// <summary>
    ///     Resolves the screen quad of a UI element that is placed in pixels.
    /// </summary>
    public Quad PlaceAbsolute(in AbsolutePosition position, in AbsoluteSize size, Vector2 pivot)
    {
        AbsolutePosition resolved = position.AllowWrapping ? position.WrapToScreen(this.viewport) : position;
        return Quad.YDown(resolved, size, pivot);
    }

    /// <summary>
    ///     Resolves the screen quad of a UI element that is authored for the reference resolution.
    /// </summary>
    public Quad PlaceReference(in UiReferenceOffset offset, in UiReferenceSize size, Vector2 pivot,
        in UiAnchor anchor, UiScaleMode scaleMode)
    {
        Vector2 scale = this.ResolveUiScale(scaleMode);
        Vector2 position = (this.viewport.ToVector2() * anchor) + (offset * scale);
        return Quad.YDown(position, size * scale, pivot);
    }

    /// <summary>
    ///     Resolves the scale vector for a UI element based on the configured scale mode.
    /// </summary>
    /// <param name="scaleMode">The requested scale mode.</param>
    /// <returns>The resolved scale vector.</returns>
    private Vector2 ResolveUiScale(UiScaleMode scaleMode)
    {
        Vector2 stretch = Vector2.Divide(this.viewport.ToVector2(), uiReferenceResolution);

        return scaleMode switch
        {
            UiScaleMode.Stretch => stretch,
            UiScaleMode.Uniform => new Vector2(MathF.Min(stretch.X, stretch.Y)),
            _ => Vector2.One
        };
    }
}