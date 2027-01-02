using Engine;
using Engine.Ecs;
using Engine.Ecs.Systems;

using Engine.Rendering;

using Engine.TextureProcessing;

using Unnamed.Components.Rendering;
using Unnamed.Resources;

namespace Unnamed.Systems;

public sealed partial class SpriteAnimationSystem : BaseSystem
{
    [ForEach]
    private static void Update(ref AnimatedSprite animatedSprite, EntityHandle e, [Resource] in Time time)
    {
        bool updated = HandleAnimationRequest(ref animatedSprite);
        if (animatedSprite.AnimationClip is null)
        {
            return;
        }

        animatedSprite.TimeInFrame += time.Delta;

        AnimationClip? clip = animatedSprite.AnimationClip;
        float secondsPerFrame = 1.0f / clip.Fps;
        if (!updated && animatedSprite.TimeInFrame < secondsPerFrame)
        {
            return;
        }

        animatedSprite.TimeInFrame -= secondsPerFrame;
        int frameCount = clip.Frames.Count;
        bool isLastFrame = animatedSprite.CurrentFrameIndex == frameCount - 1;
        if (isLastFrame)
        {
            if (!clip.Loop)
            {
                e.Commands.Remove<AnimatedSprite>();
                return;
            }

            animatedSprite.CurrentFrameIndex = 0;
        }
        else
        {
            animatedSprite.CurrentFrameIndex++;
        }

        StaticSprite currentFrame = clip.Frames[animatedSprite.CurrentFrameIndex];
        if (e.Has<Sprite>())
        {
            e.Get<Sprite>().Frame = currentFrame;
        }
        else
        {
            e.Commands.Add(new Sprite(currentFrame));
        }
    }

    private static bool HandleAnimationRequest(ref AnimatedSprite animatedSprite)
    {
        AnimationClip? requested = animatedSprite.RequestedAnimation;
        if (requested is null)
        {
            return false;
        }

        byte currentPrio = animatedSprite.AnimationClip?.Priority ?? 0;
        bool sameAnimation = ReferenceEquals(requested, animatedSprite.AnimationClip);

        if (sameAnimation || requested.Priority < currentPrio)
        {
            return false;
        }

        SetRequested(requested, ref animatedSprite);
        return true;
    }

    private static void SetRequested(AnimationClip requestedClip, ref AnimatedSprite targetSprite)
    {
        targetSprite.AnimationClip = requestedClip;
        targetSprite.CurrentFrameIndex = 0;
        targetSprite.TimeInFrame = 0f;
        targetSprite.RequestedAnimation = null;
    }
}