using UnityEngine;

public enum HitSource { Melee, Throw, Axe, Collateral }

public readonly struct HitInfo
{
    public readonly Health target;
    public readonly float damage;
    public readonly bool isHeavyAttack;
    public readonly HitSource source;

    public HitInfo(Health target, float damage, bool heavy, HitSource source)
    {
        this.target = target;
        this.damage = damage;
        this.isHeavyAttack = heavy;
        this.source = source;
    }
}


// Every hit the player deals, whatever the way (melee, throw, axe, thrown enemy). Cards listen to this.
public static class CombatEvents
{
    public static event System.Action<HitInfo> PlayerHit;
    public static void RaisePlayerHit(HitInfo hitInfo) => PlayerHit?.Invoke(hitInfo);
    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]

    static void ResetStatics() => PlayerHit = null;
}