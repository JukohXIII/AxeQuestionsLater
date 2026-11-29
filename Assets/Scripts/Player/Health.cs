using System;
using UnityEngine;

public class Health : MonoBehaviour
{
    [SerializeField] private float damagePercent = 0f;
    [Tooltip("Maximum damage at which the entity dies.")]
    [SerializeField] private float maxDamagePercent = 100f;
    private Rigidbody2D rb;
    public int GuardFacing { get; set; }
    public event Action OnBlocked;
    public float MaxHealth => maxDamagePercent;
    public float CurrentHealth => maxDamagePercent - damagePercent;
    public float DamagePercent => damagePercent;
    public float DamageRatio => Mathf.Clamp01(damagePercent / maxDamagePercent);
    public bool IsDead { get; private set; }
    //used to determine if the player should be knocked down or not from an attack
    public bool LastHitCausedKnockdown { get; private set; }
    //iframe used to prevent the player/the enemy from taking damage during knockdown or other states
    public bool IsInvincible { get; set; }
    public float KnockbackTakenMultiplier { get; set; } = 1f;
    public event Action OnHit;
    public event Action OnDeath;
    public bool HideInvincibleBlink { get; set; }
    public float LastGuardCost { get; private set; }
    // Raised after any hit that dealt damage (not on blocks): the hit entity and the damage dealt
    public static event Action<Health, float> OnAnyDamaged;
    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
    static void ResetStatics() => OnAnyDamaged = null;

    void Awake()
    {
        rb = GetComponent<Rigidbody2D>();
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

        damagePercent += damageAmount;
        OnAnyDamaged?.Invoke(this, damageAmount);
        rb.linearVelocity = knockbackDirection * knockbackForce * KnockbackTakenMultiplier;
        LastHitCausedKnockdown = causesKnockdown;

        if (damagePercent >= maxDamagePercent)
        {
            IsDead = true;
            OnDeath?.Invoke();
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
        damagePercent += amount;
        if (damagePercent >= maxDamagePercent)
        {
            IsDead = true;
            OnDeath?.Invoke();
        }
    }

    public void SetDamage(float amount)
    {
        damagePercent = Mathf.Clamp(amount, 0f, maxDamagePercent);
    }

    public void Heal(float amount)
    {
        if (IsDead || amount <= 0f) return;
        SetDamage(damagePercent - amount);
    }

    public void SetMaxDamagePercent(float value ) => maxDamagePercent = Mathf.Max(1f, value);
}
