using UnityEngine;

public class BurnStatus : Status
{
    private const float StackDecay = 4f;   // seconds without a hit before the stacks fall off

    private StatusSettings settings;
    private int stacks;
    private float burnTimer, burnTick, decayTimer;

    public BurnStatus(Health health, StatusDefinition definition) : base(health, definition) { }

    private bool IsBurning => burnTimer > 0f;

    public override bool ShowsVisual => IsBurning;
    public override bool ShowsIcon => IsBurning || stacks > 0;
    public override string Label => stacks > 0 ? stacks.ToString() : "";

    public override void Add(int amount, StatusSettings s)
    {
        settings = s;
        stacks = Mathf.Min(stacks + amount, s.stackLimit);   // stacks build up even while burning
        decayTimer = StackDecay;

        if (!IsBurning && stacks >= s.stackLimit) Ignite();   // a hit never extends a flame that is already lit
        NotifyChanged();
    }

    public override void Tick(float dt)
    {
        if (IsBurning)
        {
            burnTimer -= dt;
            burnTick += dt;
            if (burnTick >= TickInterval)
            {
                burnTick -= TickInterval;
                health.TakeDot(PlayerStats.Apply(StatType.BurnDamage, settings.damagePerSecond) * TickInterval);
            }
            if (!IsBurning)
            {
                if (stacks >= settings.stackLimit) Ignite();   // stacks were refilled during the burn: straight back on fire
                NotifyChanged();
            }
        }

        if (stacks > 0)
        {
            decayTimer -= dt;
            if (decayTimer <= 0f) { stacks = 0; NotifyChanged(); }
        }
    }

    public override void Clear()
    {
        stacks = 0;
        burnTimer = 0f;
        NotifyChanged();
    }

    void Ignite()
    {
        stacks = 0;
        burnTimer = settings.duration;
        burnTick = 0f;
    }
}