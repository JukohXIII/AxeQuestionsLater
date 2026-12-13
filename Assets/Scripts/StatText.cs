using UnityEngine;

public static class StatText
{
    public static string Name(StatType stat) => stat switch
    {
        StatType.MaxHealth      => "Max health",
        StatType.MoveSpeed      => "Move speed",
        StatType.AirJumps       => "Air jumps",
        StatType.DashCooldown   => "Dash cooldown",
        StatType.Luck           => "Luck",
        StatType.SoulGain       => "Souls gain",
        StatType.Damage         => "Damage",
        StatType.AttackSpeed    => "Attack speed",
        StatType.ComboSpeed     => "Combo speed",
        StatType.ComboWindow    => "Combo window",
        StatType.LifeSteal      => "Life steal",
        StatType.KnockbackTaken => "Knockback taken",
        StatType.HealingPower   => "Healing power",
        StatType.KillHeal       => "Heal on kill",
        StatType.CritChance     => "Critical chance",
        StatType.CritDamage     => "Critical damage",
        StatType.BurnDamage     => "Burn damage",
        StatType.PoisonDamage   => "Poison damage",
        _ => stat.ToString()
    };

    static bool LowerIsBetter(StatType s) =>
        s == StatType.DashCooldown || s == StatType.KnockbackTaken;

    static float RelativeBase(StatType s) => s switch
    {
        StatType.Luck or StatType.LifeSteal or StatType.KillHeal or StatType.CritChance => 0f,
        StatType.CritDamage => CritRoll.BaseMultiplier,
        _ => 1f
    };

    static string Absolute(StatType s, float v) => s switch
    {
        StatType.DashCooldown or StatType.ComboWindow => $"{v:0.00}s",
        StatType.AirJumps or StatType.MaxHealth => Mathf.RoundToInt(v).ToString(),   // whole numbers, MaxHealth is rounded when applied
        _ => $"{v:0.#}"
    };

    static string Percent(float v) => $"{v * 100f:+0.#;-0.#;0}%";

    public static string Preview(StatType stat, float addFlat, float addPercent)
    {
        bool hasBase = StatBases.TryGet(stat, out float baseValue);
        float b = hasBase ? baseValue : RelativeBase(stat);

        float current = PlayerStats.Apply(stat, b);
        float next = PlayerStats.Preview(stat, b, addFlat, addPercent);

        string from = hasBase ? Absolute(stat, current) : Percent(current - b);
        string to   = hasBase ? Absolute(stat, next)    : Percent(next - b);

        string color = Mathf.Approximately(current, next) ? "#FFFFFF"
            : ((next > current) != LowerIsBetter(stat) ? "#7CE38B" : "#FF7A7A");

        return $"{Name(stat)}  {from} > <color={color}>{to}</color>";
    }
}