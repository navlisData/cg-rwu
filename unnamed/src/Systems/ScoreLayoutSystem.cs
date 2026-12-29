using Engine.Ecs;
using Engine.Ecs.Systems;

using Engine.Rendering;

using OpenTK.Mathematics;

using Unnamed.Components.Tags;
using Unnamed.Components.UI;
using Unnamed.Prefabs;
using Unnamed.Resources;
using Unnamed.Texture.DigitTextures;

namespace Unnamed.Systems;

public sealed partial class ScoreLayoutSystem : BaseSystem
{
    private const int RightOffset = 10;
    private const int TopOffset = 10;
    private const int DigitGap = -3;

    [ForEach]
    [With<ScoreLayoutDirty>]
    [With<Player>]
    private static void Update(ref ScoreDigits scoreDigits, EntityHandle player, WorldView world,
        [Resource] in DigitTextureDatabase digitTextures, [Resource] in PlayerScore score)
    {
        int remainingScore = Math.Max(0, score.Value);
        int digitCount = CountDigits(remainingScore);

        for (int i = scoreDigits.digits.Length - 1; i >= digitCount; i--)
        {
            world.Commands.On(scoreDigits.digits[i]).Destroy();
        }

        Array.Resize(ref scoreDigits.digits, digitCount);

        int divisor = GetHighestDecimalDivisor(digitCount);
        for (int i = 0; i < digitCount; i++)
        {
            int value = remainingScore / divisor;
            remainingScore %= divisor;
            divisor = Math.Max(1, divisor / 10);

            DigitTexture texture = digitTextures.GetDigitTexture(value);
            Vector2 offset = CalculateDigitOffset(digitCount - 1 - i, texture, RightOffset, TopOffset, DigitGap);

            ref Entity digit = ref scoreDigits.digits[i];
            if (!world.IsAlive(digit))
            {
                digit = PrefabFactory.CreateDigit(world, texture.Texture, value, offset);
                continue;
            }

            ref UiTransform transform = ref world.Get<UiTransform>(digit);
            transform.Offset = offset;
            transform.Size = texture.Texture.Size;
            world.Get<ScoreDigit>(digit) = new ScoreDigit(value);
        }

        player.Commands.Remove<ScoreLayoutDirty>().Add<ScoreVisualDirty>();
    }

    private static Vector2 CalculateDigitOffset(
        int indexFromRight,
        DigitTexture digitTexture,
        int rightInset,
        int topInset,
        int digitGap)
    {
        float distanceFromRight = rightInset
                                  + (indexFromRight * (digitTexture.CellWidth + digitGap))
                                  + digitTexture.PaddingRight;
        float distanceFromTop = topInset + digitTexture.PaddingTop;

        return new Vector2(
            -distanceFromRight,
            distanceFromTop);
    }

    /// <summary>
    ///     Counts the decimal digits needed to represent a positive integer.
    /// </summary>
    /// <param name="value">The positive integer value.</param>
    /// <returns>The decimal digit count.</returns>
    /// <exception cref="ArgumentOutOfRangeException">
    ///     Thrown when <paramref name="value"/> is negative.
    /// </exception>
    private static int CountDigits(int value)
    {
        return value > 0 ? (int)Math.Log10(value) + 1 : 1;
    }

    /// <summary>
    ///     Calculates the highest decimal divisor for extracting digits from left to right.
    /// </summary>
    /// <param name="digitCount">Amount of decimal digits.</param>
    /// <returns>The highest decimal divisor.</returns>
    private static int GetHighestDecimalDivisor(int digitCount)
    {
        return (int)Math.Pow(10, digitCount - 1);
    }
}