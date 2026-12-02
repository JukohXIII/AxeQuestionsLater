using System.Collections.Generic;
using UnityEngine;

public class ThrownCollateral : MonoBehaviour
{
    [SerializeField] private LayerMask enemyLayers;
    [SerializeField] private float damage = 5f;
    [SerializeField] private float knockback = 8f;
    [SerializeField] private float landGrace = 0.1f;
    private float elapsed;
    private bool active;
    [SerializeField] private Vector2 hitboxSize = new (1f, 1f);
    [SerializeField] private float minSpeed = 2f;

    private Collider2D self;
    private readonly HashSet<Collider2D> alreadyHit = new ();
    private Rigidbody2D rb;
    private float impactDamage;
    private System.Action onImpact;   // extra things the thrower wants on impact (life steal, sound…)
    private Health health;

    void Awake()
    {
        self = GetComponent<Collider2D>();
        rb = GetComponent<Rigidbody2D>();
        health = GetComponent<Health>();
    }

    public void Launch(float damage = 0f, System.Action impactCallback = null)
    {
        active = true;
        elapsed = 0f;
        impactDamage = damage;
        onImpact = impactCallback;
    }

    void Impact()
    {
        if (impactDamage <= 0f) return;   // already dealt
        health.TakeDamage(impactDamage);
        ComboCounter.AddHit();
        onImpact?.Invoke();
        impactDamage = 0f;
    }

    void OnCollisionEnter2D(Collision2D collision)
    {
        if (!active || collision.collider.CompareTag("Player")) return;   // touching Lars on release doesn't count
        Impact();
    }

    void FixedUpdate()
    {
        if (!active) return;
        elapsed += Time.fixedDeltaTime;

        bool afterGrace = elapsed > landGrace;
        if (elapsed > landGrace && rb.linearVelocity.magnitude < minSpeed && self.IsTouchingLayers())
        {
            Impact();
            active = false;
            return;
        }

        foreach (Collider2D hit in Physics2D.OverlapBoxAll(transform.position, hitboxSize, 0f, enemyLayers))
        {
            if (hit == self) continue;
            if (!hit.TryGetComponent(out Health h) || h.IsDead) continue;

            alreadyHit.Add(hit);
            float side = Mathf.Sign(hit.transform.position.x - transform.position.x);
            h.TakeHit(damage, new Vector2(side, 0.5f).normalized, knockback, false);
            ComboCounter.AddHit();
            Impact();
            active = false;
            return;
        }
    }
}