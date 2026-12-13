using UnityEngine;

[CreateAssetMenu(menuName = "Game/Card Behaviours/Status On Hit", fileName = "Behaviour_")]
public class StatusOnHit : CardBehaviour
{
    [Min(1)] public int stacksPerHit = 1;
    [Tooltip("Damage is multiplied by the number of copies of the card taken")]
    public StatusSettings settings = new StatusSettings { stackLimit = 5, duration = 3f, damagePerSecond = 4f };
    [Tooltip("Extra seconds of duration for each copy of the card after the first")]
    public float durationPerExtraCopy = 0f;
    [Tooltip("Added to the stack limit every 2 copies. Burn: -1 ignites sooner. Poison: +1 allows more stacks")]
    public int limitChangePerTwoCopies = 0;

    public override ICardEffect Create() => new Runtime(this);

    private class Runtime : ICardEffect
    {
        private readonly StatusOnHit data;
        private int cardStacks = 1;

        public Runtime(StatusOnHit data) => this.data = data;

        public void Start() => CombatEvents.PlayerHit += OnHit;
        public void Stop() => CombatEvents.PlayerHit -= OnHit;
        public void SetStacks(int stacks) => cardStacks = stacks;

        void OnHit(HitInfo hit)
        {
            if (hit.target == null || hit.target.IsDead) return;

            StatusSettings s = data.settings;
            s.damagePerSecond *= cardStacks;
            s.duration += data.durationPerExtraCopy * (cardStacks - 1);
            s.stackLimit = Mathf.Max(2, s.stackLimit + data.limitChangePerTwoCopies * (cardStacks / 2));
            StatusEffects.Of(hit.target).Apply(s.definition, data.stacksPerHit, s);
        }
    }
}