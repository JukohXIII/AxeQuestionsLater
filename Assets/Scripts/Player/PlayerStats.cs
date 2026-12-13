using System;
using UnityEngine;
using System.Collections.Generic;

public enum StatType
{
    // Mirror (Character)
    MaxHealth, MoveSpeed, AirJumps, DashCooldown, SoulChance, SoulGain,
    // Sharpening stone (Axe)
    Damage, AttackSpeed, ComboSpeed, ComboWindow,
    // Cards only stats
    LifeSteal, KnockbackTaken, Luck, HealingPower, KillHeal, CritChance, CritDamage, BurnDamage, PoisonDamage
}

public enum ModifierMode { Flat, Percent }

public static class PlayerStats
{
    private class Layer
    {
        private readonly Dictionary<StatType, float> flat = new ();
        private readonly Dictionary<StatType, float> percent = new ();

        public void Add(StatType stat, ModifierMode mode, float value)
        {
            var table = mode == ModifierMode.Flat ? flat : percent;
            table.TryGetValue(stat, out float current);
            table[stat] = current + value;
        }

        public float Flat(StatType stat) => flat.TryGetValue(stat, out float v) ? v : 0f;
        public float Percent(StatType stat) => percent.TryGetValue(stat, out float v) ? v : 0f;
        public void Clear() { flat.Clear(); percent.Clear(); }
    }

    // One card effect, kept in the order it was picked: each one applies to the value as it is at that moment
    private readonly struct RunModifier
    {
        public readonly StatType stat;
        public readonly ModifierMode mode;
        public readonly float value;
        public RunModifier(StatType stat, ModifierMode mode, float value)
        {
            this.stat = stat;
            this.mode = mode;
            this.value = value;
        }
    }

    // Permanent: hub upgrades, rebuilt from the save. Run: cards, in pick order, cleared when the run ends.
    private static readonly Layer permanent = new ();
    private static readonly List<RunModifier> run = new ();

    public static event Action Changed;

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
    private static void ResetStatics()
    {
        permanent.Clear();
        run.Clear();
        Changed = null;
    }

    // Hub: (base + flat) * (1 + sum of percent bonuses). Then each card effect in pick order. Never below 0.
    public static float Apply(StatType statType, float baseValue)
    {
        float value = (baseValue + permanent.Flat(statType)) * Mathf.Max(0f, 1f + permanent.Percent(statType));
        foreach (var m in run)
            if (m.stat == statType) value = ApplyOne(value, m.mode, m.value);
        return Mathf.Max(0f, value);
    }

    private static float ApplyOne(float value, ModifierMode mode, float amount)
    {
        return mode == ModifierMode.Flat ? value + amount : value * (1f + amount);
    }

    // What the stat would be after taking a card with these summed effects (flat first, then percent, like RunCards.Take does)
    public static float Preview(StatType stat, float baseValue, float addFlat, float addPercent)
    {
        float value = Apply(stat, baseValue);
        return Mathf.Max(0f, (value + addFlat) * (1f + addPercent));
    }

    public static void AddPermanent(StatType stat, ModifierMode mode, float value)
    {
        permanent.Add(stat, mode, value);
        Changed?.Invoke();
    }

    public static void AddRun(StatType stat, ModifierMode mode, float value)
    {
        run.Add(new RunModifier(stat, mode, value));
        Changed?.Invoke();
    }

    public static void ClearPermanent() { permanent.Clear(); Changed?.Invoke(); }
    public static void ClearRun() { run.Clear(); Changed?.Invoke(); }
}