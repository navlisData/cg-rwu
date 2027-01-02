using Engine.Rendering;

using OpenTK.Mathematics;

namespace Unnamed.Components.Rendering;

/// <summary>
///     Leaves prints on the ground while the entity walks.
/// </summary>
public struct Trail
{
    public ParticleEffect Effect;
    public int ParticlesPerPrint;

    /// Distance between two prints.
    public float Spacing;

    /// Distance of the prints to the middle, alternating between left and right.
    public float SideOffset;

    public Vector3? LastPrint;
}