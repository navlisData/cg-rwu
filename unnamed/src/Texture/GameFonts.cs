using Engine.Rendering;
using Engine.TextureProcessing;

namespace Unnamed.Texture;

public static class GameFonts
{
    public static void Init(AssetStore assetStore)
    {
        string path = Path.Combine(AppContext.BaseDirectory, "Assets", "Fonts", "flavina.regular.ttf");

        assetStore.Register(GameAssets.Fonts.Medium, new Font(path, 28f));
        assetStore.Register(GameAssets.Fonts.Large, new Font(path, 48f));
    }
}