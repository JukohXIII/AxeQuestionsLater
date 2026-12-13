using UnityEngine;

public static class CritRoll
{
    // Crit Multiplier before any card bonus
    public const float BaseMultiplier = 1f;

    // Rolls a crit for one hit and returns the final damage
    public static float Apply(float damage, out bool isCrit)
    {
        float chance = Mathf.Clamp01(PlayerStats.Apply(StatType.CritChance, 0f));
        isCrit = Random.value < chance;
        if (!isCrit) return damage;

        float multiplier = PlayerStats.Apply(StatType.CritDamage, BaseMultiplier);
        return damage * multiplier;
    }
}