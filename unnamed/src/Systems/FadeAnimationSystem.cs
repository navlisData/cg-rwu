using Engine.Ecs;
using Engine.Ecs.Systems;

using Engine.Rendering;

using OpenTK.Mathematics;

using Unnamed.Components.Rendering;
using Unnamed.Resources;

namespace Unnamed.Systems;

public sealed partial class FadeAnimationSystem : BaseSystem
{
    [ForEach]
    private static void Update(ref FadeAnimation fade, ref Sprite sprite, EntityHandle e, [Resource] in DeltaTime dt)
    {
        if (!sprite.Tint.HasValue)
        {
            e.Commands.Remove<FadeAnimation>();
            return;
        }

        fade.Time += dt;
        float alpha = sprite.Tint.Value.A;

        if (fade.Time > fade.Interval)
        {
            if (fade.Repeating)
            {
                fade.Time = 0f;
                fade.Type = fade.Type == FadeAnimationType.FadeIn
                    ? FadeAnimationType.FadeOut
                    : FadeAnimationType.FadeIn;
            }
            else
            {
                e.Commands.Remove<FadeAnimation>();
                return;
            }
        }

        alpha = fade.Type switch
        {
            FadeAnimationType.FadeIn => MathHelper.Lerp(alpha, 1f, fade.Time / fade.Interval),
            FadeAnimationType.FadeOut => MathHelper.Lerp(alpha, 0f, fade.Time / fade.Interval),
            _ => alpha
        };

        sprite.Tint = sprite.Tint.Value with { A = alpha };
    }
}