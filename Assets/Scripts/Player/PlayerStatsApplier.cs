using UnityEngine;

// Pushes stats into components that hold state (Health), instead of reading them at each use
[RequireComponent(typeof(Health))]
public class PlayerStatsApplier : MonoBehaviour
{
    private Health health;
    private float baseMaxHealth;

    void Awake()
    {
        health = GetComponent<Health>();
        baseMaxHealth = health.MaxHealth;
        StatBases.Register(StatType.MaxHealth, baseMaxHealth);
    }

    void OnEnable()
    {
        PlayerStats.Changed += Refresh;
        Refresh();
    }

    void OnDisable() => PlayerStats.Changed -= Refresh;

    void Refresh()
    {
        health.SetMaxHealth(PlayerStats.Apply(StatType.MaxHealth, baseMaxHealth));
        health.KnockbackTakenMultiplier = PlayerStats.Apply(StatType.KnockbackTaken, 1f);
    }
}