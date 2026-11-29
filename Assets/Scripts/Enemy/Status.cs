using System;
using UnityEngine;
public abstract class Status
{
    protected const float TickInterval = 0.5f;

    protected readonly Health health;

    public StatusDefinition Definition { get; }
    public event Action Changed;

    public abstract bool ShowsVisual { get; }
    public abstract bool ShowsIcon { get; }
    public abstract string Label { get; }

    protected Status(Health health, StatusDefinition definition)
    {
        this.health = health;
        Definition = definition;
    }

    public abstract void Add(int stacks, StatusSettings settings);
    public abstract void Tick(float dt);
    public abstract void Clear();
    protected void NotifyChanged() => Changed?.Invoke();
}