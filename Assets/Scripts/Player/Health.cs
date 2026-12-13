using System;
using UnityEngine;
using UnityEngine.Serialization;

public class Health : MonoBehaviour
{
    [Tooltip("Maximum health of this entity. Set per prefab.")]
    [FormerlySerializedAs("maxDamagePercent")]
    [SerializeField] private float maxHealth = 100f;

    private float currentHealth;
    private Rigidbody2D rb;

    public int GuardFacing { get; set; }
    public System.Action OnBlocked;
    public float MaxHealth => maxHealth;
    public float CurrentHealth => currentHealth;
    // 0 = full health, 1 = dead. Read by DamageOverlay to tint enemies red.
    public float DamageRatio => 1f - Mathf.Clamp01(currentHealth / maxHealth);
    public bool IsDead { get; private set; }
    //used to determine if the player should be knocked down or not from an attack
    public bool LastHitCausedKnockdown { get; private set; }
    //iframe used to prevent the player/the enemy from taking damage during knockdown or other states
    public bool IsInvincible { get; set; }
    public float KnockbackTakenMultiplier { get; set; } = 1f;
    public event Action OnHit;
    public Action OnDeath;
    public bool HideInvincibleBlink { get; set; }
    public float LastGuardCost { get; private set; }
    // Raised after any hit that dealt damage (not on blocks): the hit entity and the damage dealt
    public static event Action<Health, float> OnAnyDamaged;
    // Raised when any entity dies: the one that died
    public static event Action<Health> OnAnyDied;
    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
    static void ResetStatics()
    {
        OnAnyDamaged = null;
        OnAnyDied = null;
    }

    void Awake()
    {
        rb = GetComponent<Rigidbody2D>();
        currentHealth = maxHealth;
    }

    public void TakeHit(float damageAmount, Vector2 knockbackDirection, float knockbackForce, bool causesKnockdown = false, bool breaksGuard = false, float guardCost = 1f)
    {
        if (IsDead || IsInvincible) return;
        if (!breaksGuard && GuardFacing != 0 && Mathf.Sign(knockbackDirection.x) == -GuardFacing)
        {
            rb.linearVelocity = new Vector2(knockbackDirection.x * knockbackForce * 0.3f * KnockbackTakenMultiplier, 0f);
            LastGuardCost = guardCost;
            OnBlocked?.Invoke();
            return;
        }

        currentHealth = Mathf.Max(0f, currentHealth - damageAmount);
        if (currentHealth <= 0f) IsDead = true;
        OnAnyDamaged?.Invoke(this, damageAmount);
        rb.linearVelocity = knockbackDirection * knockbackForce * KnockbackTakenMultiplier;
        LastHitCausedKnockdown = causesKnockdown;

        if (IsDead)
        {
            OnDeath?.Invoke();
            OnAnyDied?.Invoke(this);
        }
        else
        {
            OnHit?.Invoke();
        }
    }

    // Damage over time: no knockback, no hitstun, ignores i-frames.
    // Deliberately does NOT raise OnAnyDamaged: the target health bar must not jump to a burning enemy.
    public void TakeDot(float amount)
    {
        if (IsDead || amount <= 0f) return;
        currentHealth = Mathf.Max(0f, currentHealth - amount);
        if (currentHealth <= 0f)
        {
            IsDead = true;
            OnDeath?.Invoke();
            OnAnyDied?.Invoke(this);
        }
    }

    public void Heal(float amount)
    {
        if (IsDead || amount <= 0f) return;
        currentHealth = Mathf.Min(maxHealth, currentHealth + amount);
    }

    // Changes the max and adjusts current health with the same rule as everywhere else (see AdjustForMaxChange)
    public void SetMaxHealth(float value)
    {
        float newMax = Mathf.Max(1f, Mathf.Round(value));
        currentHealth = AdjustForMaxChange(currentHealth, maxHealth, newMax);
        maxHealth = newMax;
    }

    // Puts back the health saved at the end of the previous stage.
    public void Restore(float savedHealth)
    {
        currentHealth = Mathf.Min(savedHealth, maxHealth);
    }

    // A higher max heals by the difference, a lower max only caps current health.
    private static float AdjustForMaxChange(float current, float oldMax, float newMax)
    {
        return Mathf.Min(newMax, current + Mathf.Max(0f, newMax - oldMax));
    }
}
