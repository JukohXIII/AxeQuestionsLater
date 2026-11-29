using System.Collections.Generic;
using Unity.VisualScripting;
using UnityEngine;

[System.Serializable]
public struct StatusSettings
{
    [Tooltip("Burn: stacks needed to ignite. Poison: maximum stacks")] public int stackLimit;
    [Tooltip("Seconds the status lasts after the last hit")] public float duration;
    [Tooltip("Damage per second. Poison multiplies it by its stacks")] public float damagePerSecond;
    public StatusDefinition definition;
}

// Holds every status on on entity, ticks them, and shows their effect prefabs
[RequireComponent(typeof(Health))]
public class StatusEffects : MonoBehaviour
{
    public static StatusEffects Of(Health health) =>
        health.TryGetComponent(out StatusEffects fx) ? fx : health.gameObject.AddComponent<StatusEffects>();

    public event System.Action Changed;
    public IReadOnlyList<Status> Statuses => statuses;

    private readonly List<Status> statuses = new();
    private readonly Dictionary<StatusDefinition, Status> byDefinition = new();
    private readonly Dictionary<StatusDefinition, GameObject> visuals = new();
    private Health health;
    private Collider2D body;

    void Awake()
    {
        health = GetComponent<Health>();
        body = GetComponent<Collider2D>();
    }

    public void Apply(StatusDefinition definition, int stacks, StatusSettings settings)
    {
        if (definition == null)
        {
            Debug.LogWarning($"{name}: a status was applied without a StatusDefintion", this);
            return;
        }

        if (!byDefinition.TryGetValue(definition, out Status status))
        {
            status = Create(definition);
            byDefinition[definition] = status;
            statuses.Add(status);
            status.Changed += OnStatusChanged;
        }
        status.Add(stacks, settings);
    }

    Status Create(StatusDefinition definition) => definition.kind switch
    {
        StatusKind.Burn => new BurnStatus(health, definition),
        StatusKind.Poison => new PoisonStatus(health, definition),
        _ => throw new System.ArgumentOutOfRangeException(nameof(definition), "Unknown status kind")
    };

    void Update()
    {
        if (health.IsDead)
        {
            foreach (Status s in statuses) s.Clear();
            enabled = false;
            return;
        }

        foreach (Status s in statuses) s.Tick(Time.deltaTime);
    }

    void OnStatusChanged()
    {
        foreach (Status s in statuses) SetVisual(s.Definition, s.ShowsVisual);
        Changed?.Invoke();
    }

    void SetVisual(StatusDefinition definition, bool active)
    {
        if (definition.visual == null) return;

        visuals.TryGetValue(definition, out GameObject instance);

        if (active && instance == null)
        {
            GameObject spawned = Spawn(definition);
            if (spawned != null) visuals[definition] = spawned;
        }
        else if (!active && instance != null)
        {
            Destroy(instance);
            visuals.Remove(definition);
        }
    }

    GameObject Spawn(StatusDefinition definition)
    {
        if (body == null) return null;

        GameObject instance = Instantiate(definition.visual, body.bounds.center, Quaternion.identity, transform);

        SpriteRenderer sprite = instance.GetComponent<SpriteRenderer>();
        if (sprite != null && sprite.sprite != null)
        {
            float spriteHeight = sprite.sprite.bounds.size.y * sprite.transform.localScale.y;
            float wanted = body.bounds.size.y * definition.heightRatio;
            float parentScale = Mathf.Abs(transform.lossyScale.y);
            instance.transform.localScale = Vector3.one * (wanted / spriteHeight / parentScale);
        }
        return instance;
    }
}