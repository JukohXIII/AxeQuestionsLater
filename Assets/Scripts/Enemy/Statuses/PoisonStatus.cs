using Unity.VisualScripting.FullSerializer;
using UnityEngine;

public class PoisonStatus : Status
{
    private StatusSettings settings;
    private int stacks;
    private float timer, tick;

    public PoisonStatus(Health health, StatusDefinition definition) : base(health, definition) { }

    public override bool ShowsVisual => stacks > 0;
    public override bool ShowsIcon => stacks > 0;
    public override string Label => stacks.ToString();

    public override void Add(int amount, StatusSettings s)
    {
        settings = s;
        if (stacks == 0) tick = 0f;
        stacks = Mathf.Min(stacks + amount, s.stackLimit);
        timer = s.duration;
        NotifyChanged();
    }

    public override void Tick(float dt)
    {
        if (stacks <= 0) return;

        timer -= dt;
        tick += dt;
        if (tick >= TickInterval)
        {
            tick -= TickInterval;
            health.TakeDot(PlayerStats.Apply(StatType.PoisonDamage, settings.damagePerSecond) * stacks * TickInterval);
        }
        if (timer <= 0f) { stacks = 0; NotifyChanged(); }
    }

    public override void Clear()
    {
        stacks = 0;
        NotifyChanged();
    }
}