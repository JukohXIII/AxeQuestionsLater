using System;
using UnityEngine;

public class AxeProjectile : MonoBehaviour
{
    private enum AxeState { Flying, Stuck, Returning }

    [Header("Throw")]
    [SerializeField] private float throwSpeed = 18f;
    [SerializeField] private float gravity = 20f;      // pulls the axe down into an arc
    [SerializeField] private float damage = 10f;
    [SerializeField] private float knockback = 6f;

    [Header("Return")]
    [SerializeField] private float autoReturnTime = 4f;   // seconds stuck before it comes back by itself
    private float stuckTimer;
    [SerializeField] private float returnSpeed = 25f;
    [SerializeField] private float catchDistance = 0.5f;

    [Header("Detection")]
    [SerializeField] private float radius = 0.3f;
    [SerializeField] private LayerMask enemyLayers;     // Enemy
    [SerializeField] private LayerMask stickLayers;     // Ground, Platform, Wall
    [SerializeField] private LayerMask wallLayers;      // Wall
    [SerializeField] private float wallBounce = 0.3f;   // how much speed it keeps after the bounce
    [SerializeField] private float hitStopDuration = 0.12f;
    private bool bounced;

    [Header("Stick pose")]
    [SerializeField] private float groundStickAngle = -135f;   // head down into the floor
    [SerializeField] private float enemyStickAngle = -45f;     // head forward into the enemy
    [SerializeField] private float embedDepth = 0.35f;   // how far into the enemy's collider the axe sinks

    public event Action OnCaught;   // Lars listens to get the axe back

    private AxeState state;
    private Vector2 velocity;
    private bool hasHitEnemy;       // only the first enemy gets hit
    private Transform owner;
    private Transform stuckTo;      // enemy we're stuck in (null = ground/wall)
    private Health stuckHealth;
    private Vector3 stuckOffset;
    private Animator animator;

    void Awake() { animator = GetComponent<Animator>(); }

    public void Launch(Transform thrower, int facing)
    {
        owner = thrower;
        velocity = new Vector2(facing * throwSpeed, 0f);
        Vector3 scale = transform.localScale;
        scale.x = Mathf.Abs(scale.x) * facing;   // -0.15 when thrown left
        transform.localScale = scale;
        state = AxeState.Flying;
    }

    void Update()
    {
        if (state == AxeState.Flying) Fly();
        else if (state == AxeState.Stuck)
        {
            FollowTarget();
            stuckTimer += Time.deltaTime;
            if (state == AxeState.Stuck && stuckTimer >= autoReturnTime)
            {
                PlaytestLog.Action("AxeAutoReturn");
                StartReturn();
            }
        }
        else if (state == AxeState.Returning) ReturnToOwner();
    }

    void Fly()
    {
        velocity.y -= gravity * Time.deltaTime;
        transform.position += (Vector3)(velocity * Time.deltaTime);
        if (IsOffScreen()) { StartReturn(); return; }

        if (!hasHitEnemy)
        {
            Collider2D hit = Physics2D.OverlapCircle(transform.position, radius, enemyLayers);
            if (hit != null && hit.TryGetComponent(out Health h) && !h.IsDead)
            {
                hasHitEnemy = true;
                float dealt = CritRoll.Apply(PlayerStats.Apply(StatType.Damage, damage), out _);
                h.TakeHit(dealt, new Vector2(Mathf.Sign(velocity.x), 0.3f).normalized, knockback);
                ComboCounter.AddHit();
                AudioManager.Play(Sfx.HitHeavy);
                owner.GetComponent<PlayerCombat>().TriggerHitStop(hitStopDuration);
                StickTo(hit.transform, h, hit);
                return;
            }
        }

        if (!bounced && Physics2D.OverlapCircle(transform.position, radius, wallLayers))
        {
            bounced = true;
            hasHitEnemy = true;  // a bounced axe is harmless
            velocity = new Vector2(-velocity.x * wallBounce, 0f);
            return;
        }

        if (Physics2D.OverlapCircle(transform.position, radius, stickLayers))
            StickTo(null, null, null);
    }

    void StickTo(Transform target, Health h, Collider2D col)
    {
        stuckTimer = 0f;
        state = AxeState.Stuck;
        stuckTo = target;
        stuckHealth = h;

        if (col != null)
        {
            // Sink into the body from the side it came from, and keep it within the collider's height
            Bounds b = col.bounds;
            float side = Mathf.Sign(velocity.x);
            float x = b.center.x - side * Mathf.Max(0f, b.extents.x - embedDepth);
            float y = Mathf.Clamp(transform.position.y, b.min.y + 0.1f, b.max.y - 0.1f);
            transform.position = new Vector3(x, y, transform.position.z);
        }

        if (target != null) stuckOffset = transform.position - target.position;
        animator.enabled = false;   // stop spinning
        float angle = target != null ? enemyStickAngle : groundStickAngle;
        transform.localEulerAngles = new Vector3(0f, 0f, angle);
    }

    public void Recall()
    {
        if (state != AxeState.Stuck) return;   // player can only recall a stuck axe
        StartReturn();
    }

    void StartReturn()
    {
        state = AxeState.Returning;
        stuckTo = null;
        animator.enabled = true;   // spin again on the way back
    }

    void FollowTarget()
    {
        if (stuckTo == null) return;   // stuck in ground/wall: stay put

        if (stuckHealth.IsDead)        // enemy died: the axe drops
        {
            stuckTo = null;
            velocity = Vector2.zero;
            state = AxeState.Flying;   // falls until it hits the ground
            return;
        }
        transform.position = stuckTo.position + stuckOffset;
    }

    void ReturnToOwner()
    {
        transform.position = Vector2.MoveTowards(transform.position, owner.position, returnSpeed * Time.deltaTime);
        if (Vector2.Distance(transform.position, owner.position) <= catchDistance)
        {
            OnCaught?.Invoke();
            Destroy(gameObject);
        }
    }

    bool IsOffScreen()
    {
        Vector3 view = Camera.main.WorldToViewportPoint(transform.position);
        return view.x < -0.1f || view.x > 1.1f || view.y < -0.1f;
    }
}