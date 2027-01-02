using Engine.Ecs;

using Unnamed.Components.General;

namespace Unnamed.Utils.Health;

/// <summary>
///     Health mutation helpers for entities addressed via <see cref="EntityHandle"/>.
///     All methods clamp values.
/// </summary>
public static class EntityHealthExtension
{
    /// <summary>
    ///     Sets the entity's current hitpoints, clamped to [0, MaxHealthUnits].
    /// </summary>
    /// <param name="handle">Handle providing world context and entity identity.</param>
    /// <param name="newHealthUnits">New hitpoints value (pre-clamp).</param>
    /// <returns><c>true</c> if the value changed; otherwise <c>false</c>.</returns>
    public static bool SetHealthUnits(this in EntityHandle handle, int newHealthUnits)
    {
        ref EntityStats entityStats = ref handle.Get<EntityStats>();

        int clamped = Math.Clamp(newHealthUnits, 0, entityStats.MaxHealthUnits);
        if (entityStats.Hitpoints == clamped)
        {
            return false;
        }

        entityStats.SetHitpoints(clamped);
        return true;
    }

    /// <summary>
    ///     Adds a delta to the entity's current hitpoints (negative = damage, positive = heal)
    ///     and clamps the result.
    /// </summary>
    /// <param name="handle">Handle providing world context and entity identity.</param>
    /// <param name="deltaHealthUnits">Delta to apply to current hitpoints.</param>
    /// <returns><c>true</c> if the value changed; otherwise <c>false</c>.</returns>
    public static bool AddHealthUnits(this in EntityHandle handle, int deltaHealthUnits)
    {
        int healthUnits = handle.Get<EntityStats>().Hitpoints;
        return handle.SetHealthUnits(healthUnits + deltaHealthUnits);
    }

    /// <summary>
    ///     Applies damage in health units (always reduces hitpoints).
    /// </summary>
    /// <param name="handle">Handle providing world context and entity identity.</param>
    /// <param name="healthUnits">Damage amount (negative values are treated as 0).</param>
    /// <returns><c>true</c> if the value changed; otherwise <c>false</c>.</returns>
    public static bool AddDamage(this in EntityHandle handle, int healthUnits)
    {
        int dmg = Math.Max(0, healthUnits);
        return handle.AddHealthUnits(-dmg);
    }

    /// <summary>
    ///     Applies healing in health units (always increases hitpoints).
    /// </summary>
    /// <param name="handle">Handle providing world context and entity identity.</param>
    /// <param name="healthUnits">Heal amount (negative values are treated as 0).</param>
    /// <returns><c>true</c> if the value changed; otherwise <c>false</c>.</returns>
    public static bool AddHealth(this in EntityHandle handle, int healthUnits)
    {
        int heal = Math.Max(0, healthUnits);
        return handle.AddHealthUnits(heal);
    }

    /// <summary>
    ///     Adds a delta to the entity's maximum hitpoints (negative = reduce max, positive = increase max),
    ///     clamps the maximum to [0, AbsoluteMaxHealthUnits], and optionally clamps current hitpoints to the new maximum.
    /// </summary>
    /// <param name="handle">Handle providing world context and entity identity.</param>
    /// <param name="deltaMaxHealthUnits">Delta to apply to maximum hitpoints.</param>
    /// <param name="clampCurrent">If <c>true</c>, clamps current hitpoints to the new maximum.</param>
    /// <returns><c>true</c> if max hitpoints (or clamped current hitpoints) changed; otherwise <c>false</c>.</returns>
    public static bool AddMaxHealthUnits(this in EntityHandle handle, int deltaMaxHealthUnits, bool clampCurrent = true)
    {
        ref EntityStats entityStats = ref handle.Get<EntityStats>();
        return handle.SetMaxHealthUnits(entityStats.MaxHealthUnits + deltaMaxHealthUnits, clampCurrent);
    }

    /// <summary>
    ///     Sets the maximum hitpoints, clamps it to [0, AbsoluteMaxHealthUnits], and optionally clamps
    ///     current hitpoints to the new maximum.
    /// </summary>
    /// <param name="handle">Handle providing world context and entity identity.</param>
    /// <param name="newMaxHealthUnits">New maximum hitpoints value (pre-clamp).</param>
    /// <param name="clampCurrent">If <c>true</c>, clamps current hitpoints to the new maximum.</param>
    /// <returns><c>true</c> if max hitpoints (or clamped current hitpoints) changed; otherwise <c>false</c>.</returns>
    public static bool SetMaxHealthUnits(this in EntityHandle handle, int newMaxHealthUnits, bool clampCurrent = true)
    {
        ref EntityStats entityStats = ref handle.Get<EntityStats>();

        int absoluteMax = Math.Max(0, entityStats.AbsoluteMaxHealthUnits);
        int max = Math.Clamp(newMaxHealthUnits, 0, absoluteMax);

        bool changed = entityStats.MaxHealthUnits != max;
        entityStats.SetMaxHealthUnits(max);

        if (clampCurrent)
        {
            int clampedCurrent = Math.Clamp(entityStats.Hitpoints, 0, entityStats.MaxHealthUnits);
            if (clampedCurrent != entityStats.Hitpoints)
            {
                entityStats.SetHitpoints(clampedCurrent);
                changed = true;
            }
        }

        return changed;
    }
}