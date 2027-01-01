using engine.TextureProcessing;

namespace unnamed.Components.Physics;

public struct Projectile
{
    public int Damage;
    public int ExplosionRadius;
    public AssetRef<AnimationClip> ExplosionAnimation;
}