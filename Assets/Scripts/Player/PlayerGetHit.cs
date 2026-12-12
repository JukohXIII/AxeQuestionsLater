using UnityEngine;

public class PlayerGetHit : MonoBehaviour
{
    [SerializeField] private float hitstunDuration = 0.3f;
    [SerializeField] private float knockdownDuration = 1.2f;
    [SerializeField] private float landingStun = 0.1f;

    // ---------- References ----------
    private Health health;
    private PlayerCombat playerCombat;
    private PlayerMovement playerMovement;

    // ---------- State ----------
    public bool KnockdownLanded => knockdownLanded;
    private float timer;
    private bool knockdownLanded;
    private float landCheckDelay;
    private bool wasAirborne;


    void Awake()
    {
        health = GetComponent<Health>();
        playerCombat = GetComponent<PlayerCombat>();
        playerMovement = GetComponent<PlayerMovement>();
    }

    void OnEnable()  { health.OnHit += HandleHit; }
    void OnDisable() { health.OnHit -= HandleHit; }

    void HandleHit()
    {
        ComboCounter.Break();
        if (health.LastHitCausedKnockdown)
        {
            playerCombat.Interrupt(PlayerCombat.PlayerState.Knockdown);
            timer = knockdownDuration;
            knockdownLanded = false;   // invincibility starts when he lands
            landCheckDelay = 0.2f;
        }
        else
        {
            playerCombat.Interrupt(PlayerCombat.PlayerState.Hurt);
            timer = hitstunDuration;
            wasAirborne = false;
        }
    }

    void Start()
    {
        // carry health over from the previous stage (nothing saved = new run, stay at full health)
        if (RunData.PlayerMaxHealth > 0f)
            health.Restore(RunData.PlayerHealth);
    }

    void Update()
    {
        if (playerCombat.state == PlayerCombat.PlayerState.Defeated) return;
        var state = playerCombat.state;
        if (state != PlayerCombat.PlayerState.Hurt && state != PlayerCombat.PlayerState.Knockdown) return;
        if (state == PlayerCombat.PlayerState.Knockdown && !knockdownLanded)
        {
            landCheckDelay -= Time.deltaTime;
            if (landCheckDelay > 0f || !playerMovement.IsGrounded) return;
            knockdownLanded = true;
            health.IsInvincible = true;
            timer = knockdownDuration;
        }

        timer -= Time.deltaTime;
        if (timer > 0f) return;
        if (state == PlayerCombat.PlayerState.Hurt)
        {
            if (!playerMovement.IsGrounded) { wasAirborne = true; return; }
            if (wasAirborne) { wasAirborne = false; timer = landingStun; return; }
        }

        if (state == PlayerCombat.PlayerState.Knockdown) health.IsInvincible = false;
        playerCombat.Interrupt(PlayerCombat.PlayerState.Normal);
    }
}