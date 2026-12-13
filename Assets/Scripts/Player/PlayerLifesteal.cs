using UnityEngine;

[RequireComponent(typeof(Health))]
public class PlayerLifeSteal : MonoBehaviour
{
    private Health health;
    void Awake()
    {
        health = GetComponent<Health>();
    }

    void OnEnable()
    {
        Health.OnAnyDamaged += HandleDamaged;
        Health.OnAnyDied += HandleDied;
    }

     void OnDisable()
    {
        Health.OnAnyDamaged -= HandleDamaged;
        Health.OnAnyDied -= HandleDied;
    }

    void HandleDamaged(Health target, float damage)
    {
        if (target == null || target == health) return;
        float ratio = PlayerStats.Apply(StatType.LifeSteal, 0f);
        if (ratio > 0f) health.Heal(PlayerHealing.Boost(damage * ratio));
    }

    void HandleDied(Health target)
    {
        if (target == health) return;
        float ratio = PlayerStats.Apply(StatType.KillHeal, 0f);
        if (ratio > 0f) health.Heal(PlayerHealing.Boost(target.MaxHealth * ratio));
    }
}