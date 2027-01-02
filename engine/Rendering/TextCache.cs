using Engine.TextureProcessing;

namespace Engine.Rendering;

/// <summary>
///     Keeps the textures of all texts that are on screen.
/// </summary>
internal sealed class TextCache : IDisposable
{
    private readonly Dictionary<Text, Texture2D> textures = [];
    private readonly HashSet<Text> used = [];

    public void Dispose()
    {
        this.used.Clear();
        this.FreeUnused();
    }

    public Texture2D Get(in Text text)
    {
        this.used.Add(text);
        if (!this.textures.TryGetValue(text, out Texture2D? texture))
        {
            texture = text.Font.CreateTexture(text.Value, text.Color, text.Alignment);
            this.textures.Add(text, texture);
        }

        return texture;
    }

    /// <summary>
    ///     Frees the textures that were not requested since the last call. They must not be waiting to be drawn.
    /// </summary>
    public void FreeUnused()
    {
        foreach ((Text text, Texture2D texture) in this.textures)
        {
            if (!this.used.Contains(text))
            {
                texture.Dispose();
                this.textures.Remove(text);
            }
        }

        this.used.Clear();
    }
}