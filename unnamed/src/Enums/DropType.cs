using Engine.Ecs;

using Engine.TextureProcessing;

using Unnamed.Components.Drops;
using Unnamed.Texture;

namespace Unnamed.Enums;

public enum DropType : byte
{
    UpdateHealthDrop = 0,
    MaxHealthDrop = 1
}

public static class DropTypeExtensions
{
    public static AssetRef<StaticSprite> GetAsset(this DropType type)
    {
        return type switch
        {
            DropType.UpdateHealthDrop => GameAssets.Drops.RedHeart,
            DropType.MaxHealthDrop => GameAssets.Drops.BlueHeart,
            _ => throw new ArgumentOutOfRangeException(nameof(type), type, null)
        };
    }

    public static void AddDefaultDropComponent(this EntityCommands commands, DropType type)
    {
        switch (type)
        {
            case DropType.UpdateHealthDrop:
                commands.Add(UpdateHealthDrop.Default);
                break;

            case DropType.MaxHealthDrop:
                commands.Add(MaxHealthDrop.Default);
                break;

            default:
                throw new ArgumentOutOfRangeException(nameof(type), type, null);
        }
    }
}