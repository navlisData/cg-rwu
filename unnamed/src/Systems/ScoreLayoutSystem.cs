using Engine.Ecs;
using Engine.Ecs.Systems;

using engine.Rendering;

using OpenTK.Mathematics;

using unnamed.Components.Tags;
using unnamed.Components.UI;
using unnamed.Prefabs;
using unnamed.Resources;
using unnamed.Texture.DigitTextures;

namespace unnamed.systems;

public sealed partial class ScoreLayoutSystem : BaseSystem
{
    private const int RightOffset = 10;
    private const int TopOffset = 10;
    private const int DigitGap = -3;

    [ForEach]
    [With<ScoreLayoutDirty>]
    [With<Player>]
    private static void Update(ref ScoreDigits scoreDigits, Entity player, World world,
        [Resource] in DigitTextureDatabase digitTextures, [Resource] in PlayerScore score)
    {
        int playerScore = Math.Max(0, score.Value);
        int requiredDigitCount = CountDigits(playerScore);

        EnsureExactDigitCount(ref scoreDigits, requiredDigitCount, world, in digitTextures);
        UpdateDigitValuesAndOffsets(ref scoreDigits, playerScore, requiredDigitCount, world, in digitTextures);

        world.Commands.On(player).Remove<ScoreLayoutDirty>().Add<ScoreVisualDirty>();
    }

    /// <summary>
    ///     Updates digit values, texture-dependent layout offsets, and texture-dependent reference sizes.
    /// </summary>
    /// <param name="scoreDigits">Score digit binding component.</param>
    /// <param name="score">Current non-negative score value.</param>
    /// <param name="digitCount">Amount of digits required to display the score.</param>
    /// <param name="world">World containing the digit entities.</param>
    /// <param name="digitTextures">Precomputed digit texture database.</param>
    private static void UpdateDigitValuesAndOffsets(
        ref ScoreDigits scoreDigits,
        int score,
        int digitCount,
        World world,
        in DigitTextureDatabase digitTextures)
    {
        int divisor = GetHighestDecimalDivisor(digitCount);

        for (int slotIndex = 0; slotIndex < digitCount; slotIndex++)
        {
            int digitValue = score / divisor;
            score %= divisor;

            if (divisor > 1)
            {
                divisor /= 10;
            }

            Entity digitEntity = ResolveOrCreateDigit(ref scoreDigits, slotIndex, world, in digitTextures);
            EntityHandle digitHandle = world.Handle(digitEntity);

            DigitTexture digitTexture = digitTextures.GetDigitTexture(digitValue);

            digitHandle.Ensure<ScoreDigit>();

            ref UiTransform transform = ref digitHandle.Get<UiTransform>();
            ref ScoreDigit scoreDigit = ref digitHandle.Get<ScoreDigit>();

            int indexFromRight = digitCount - 1 - slotIndex;

            transform.Offset = CalculateDigitOffset(
                indexFromRight,
                digitTexture,
                RightOffset,
                TopOffset,
                DigitGap);

            transform.Size = digitTexture.Texture.Size;

            scoreDigit = new ScoreDigit(digitValue);
        }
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
    ///     Resolves an existing digit entity or creates a replacement if the stored reference is no longer alive.
    /// </summary>
    /// <param name="scoreDigits">Score digit binding component.</param>
    /// <param name="slotIndex">Digit slot index to resolve.</param>
    /// <param name="world">World containing the digit entities.</param>
    /// <param name="digitTextures">Precomputed digit texture database.</param>
    /// <returns>The resolved or newly created digit entity.</returns>
    private static Entity ResolveOrCreateDigit(
        ref ScoreDigits scoreDigits,
        int slotIndex,
        World world,
        in DigitTextureDatabase digitTextures)
    {
        Entity digitEntity = scoreDigits.digits[slotIndex];
        if (world.IsAlive(digitEntity))
        {
            return digitEntity;
        }

        DigitTexture initialDigitTexture = digitTextures.GetDigitTexture(0);

        Entity replacement = PrefabFactory.CreateDigit(
            world,
            initialDigitTexture.Texture,
            0);

        scoreDigits.digits[slotIndex] = replacement;

        return replacement;
    }

    /// <summary>
    ///     Ensures the score HUD has exactly the required amount of digit entities.
    /// </summary>
    /// <param name="scoreDigits">Score digit binding component.</param>
    /// <param name="requiredDigitCount">Required digit entity count.</param>
    /// <param name="world">World containing the digit entities.</param>
    /// <param name="digitTextures">Precomputed digit texture database.</param>
    private static void EnsureExactDigitCount(
        ref ScoreDigits scoreDigits,
        int requiredDigitCount,
        World world,
        in DigitTextureDatabase digitTextures)
    {
        int currentDigitCount = scoreDigits.digits.Length;
        if (currentDigitCount == requiredDigitCount)
        {
            return;
        }

        // Shrink
        if (currentDigitCount > requiredDigitCount)
        {
            for (int i = currentDigitCount - 1; i >= requiredDigitCount; i--)
            {
                world.DestroyEntity(scoreDigits.digits[i]);
            }

            Array.Resize(ref scoreDigits.digits, requiredDigitCount);
            return;
        }

        // Grow
        Array.Resize(ref scoreDigits.digits, requiredDigitCount);

        DigitTexture initialDigitTexture = digitTextures.GetDigitTexture(0);
        for (int i = currentDigitCount; i < requiredDigitCount; i++)
        {
            scoreDigits.digits[i] = PrefabFactory.CreateDigit(
                world,
                initialDigitTexture.Texture,
                0);
        }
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