using UnityEngine;

public class AnimationEventRelay : MonoBehaviour
{
    private PlayerCombat playerCombat;

    void Awake() { playerCombat = GetComponentInParent<PlayerCombat>(); }

    public void AttackImpact() { playerCombat.OnAttackImpact(); }
}