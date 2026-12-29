using Engine.Ecs;
using Engine.Ecs.Systems;

using engine.Rendering;

using OpenTK.Mathematics;

using unnamed.Components.Rendering;
using unnamed.Resources;

namespace unnamed.Systems;

public sealed partial class PulseAnimationSystem : BaseSystem
{
    /// <summary>
    ///     Applies a sine-based pulse to Transform.Size while keeping Transform.Scale unchanged.
    /// </summary>
    [ForEach]
    [With<Sprite>]
    private static void Update(ref PulseAnimation pulse, ref Transform transform, [Resource] in DeltaTime dt)
    {
        pulse.TimeSeconds += dt;

        float multiplier = ComputeMultiplier(
            pulse.TimeSeconds,
            pulse.FrequencyHz,
            pulse.PhaseRadians,
            pulse.MultiplierMean,
            pulse.MultiplierAmplitude
        );

        transform.Size = pulse.BaseSize * multiplier;
    }

    /// <summary>
    ///     Computes a multiplier using mean + amplitude * sin(...) and clamps it to remain positive.
    /// </summary>
    /// <param name="timeSeconds">Elapsed time in seconds.</param>
    /// <param name="frequencyHz">Pulse frequency in Hertz.</param>
    /// <param name="phaseRadians">Phase offset in radians.</param>
    /// <param name="meanMultiplier">Mean multiplier value.</param>
    /// <param name="amplitudeMultiplier">Amplitude around the mean.</param>
    /// <returns>A strictly positive multiplier suitable for scaling a size.</returns>
    private static float ComputeMultiplier(
        float timeSeconds,
        float frequencyHz,
        float phaseRadians,
        float meanMultiplier,
        float amplitudeMultiplier)
    {
        float clampedAmplitude = Math.Clamp(amplitudeMultiplier, 0f, 0.95f);
        float safeMean = meanMultiplier <= 0f ? 1f : meanMultiplier;

        float angularFrequency = MathHelper.TwoPi * MathF.Max(0f, frequencyHz);
        float sine = MathF.Sin((timeSeconds * angularFrequency) + phaseRadians);

        return Math.Clamp(safeMean + (clampedAmplitude * sine), 0.001f, 1000f);
    }
}